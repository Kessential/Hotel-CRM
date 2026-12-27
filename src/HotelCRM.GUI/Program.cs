// Composition Root of the web app. For now it only wires Razor Pages; the BLL/DAL objects are
// created here by hand (new ...) once they move to SQLite.
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
// --- [TV2] usings ---
using HotelCRM.BLL.Observers;
using HotelCRM.BLL.Reporting;
using HotelCRM.BLL.Segments;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Loyalty;
// --- [TV2] end ---
// --- [TV1] usings ---
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Security.Claims;
using HotelCRM.BLL.Factories;
using HotelCRM.BLL.Queries;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Surveys;
using HotelCRM.Domain.Tickets;
using HotelCRM.GUI;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
// Microsoft.AspNetCore.Authentication has an (obsolete) SystemClock too; ours is the IClock one.
using SystemClock = HotelCRM.GUI.SystemClock;
// --- [TV1] end ---

// The content root is the program's own folder, not the current directory, so appsettings.json and
// wwwroot are still found when the published app is started from somewhere else.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});
// The build output has no wwwroot of its own: this reads the manifest that points to the source files.
// ASP.NET Core only does it by itself in Development; a published app has no manifest and is not affected.
builder.WebHost.UseStaticWebAssets();

// Razor escapes every non-ASCII letter as &#x...; by default. Allowing all Unicode ranges keeps
// Vietnamese text readable in the page source; <, >, & and quotes are still escaped (XSS stays blocked).
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// "/" opens the home page; every other page keeps its frm name as its URL (/frm201_dm_customer).
builder.Services.AddRazorPages(options => options.Conventions.AddPageRoute("/frm001_main", ""));

// --- [TV1] Configuration and clock (07-thiet-ke-lop.md 5.2, step 1) ---
// Read once here and handed to the services by constructor; no configuration singleton.
// A missing key reads as 0, so BusinessSettings throws now and the app does not start with a wrong limit.
var businessSettings = new BusinessSettings(
    builder.Configuration.GetValue<int>("Business:MaxActiveTickets"),
    builder.Configuration.GetValue<int>("Business:ReopenDays"));
// The only real clock; pages and services see IClock, tests use FixedClock.
builder.Services.AddSingleton<IClock>(new SystemClock());
// The ticket pages show the limits next to the agents ("đang giữ 3/5") and the reopen window; the same object, by constructor.
builder.Services.AddSingleton(businessSettings);
// --- [TV1] end ---

// --- [TV1] Database and per-request objects (07-thiet-ke-lop.md 5.2, steps 1-2) ---
// The file sits next to the program, like appsettings.json; the scripts are copied there by HotelCRM.GUI.csproj.
string databasePath = Path.Combine(
    AppContext.BaseDirectory,
    builder.Configuration["Database:Path"] ?? throw new InvalidOperationException("Thiếu khóa Database:Path trong appsettings.json."));
DatabaseInitializer.CreateIfMissing(
    databasePath,
    Path.Combine(AppContext.BaseDirectory, "Database", "schema.sql"),
    Path.Combine(AppContext.BaseDirectory, "Database", "seed.sql"));
// ReadWrite, not ReadWriteCreate: if the file disappears while the app runs, requests fail instead of
// silently creating an empty database without tables.
string connectionString = new SqliteConnectionStringBuilder
{
    DataSource = databasePath,
    Mode = SqliteOpenMode.ReadWrite,
}.ToString();
// One UnitOfWork per request: it holds the open transaction, so two requests must never share it.
// The container only hands out the objects built here and disposes the UnitOfWork when the request ends.
builder.Services.AddScoped(_ => new UnitOfWork(connectionString));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
builder.Services.AddScoped<IEmployeeRepository>(sp => new EmployeeRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped(sp => new AuthService(sp.GetRequiredService<IEmployeeRepository>()));
// The table of ticket kinds (Factory Method, 07-thiet-ke-lop.md 7.1): adding a kind is one class, one factory and
// one line here. Built once; the factories keep no state.
IReadOnlyDictionary<string, TicketFactory> ticketFactories = new TicketFactory[]
{
    new ComplaintTicketFactory(),
    new ServiceRequestTicketFactory(),
    new MaintenanceTicketFactory(),
}.ToDictionary(factory => factory.TypeKey);
builder.Services.AddScoped<IDepartmentRepository>(sp => new DepartmentRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped<ITicketRepository>(sp => new TicketRepository(
    sp.GetRequiredService<UnitOfWork>(),
    (type, snapshot) => TicketFactory.Find(ticketFactories, type).Restore(snapshot)));
builder.Services.AddScoped(sp => new EmployeeService(
    sp.GetRequiredService<IEmployeeRepository>(),
    sp.GetRequiredService<IDepartmentRepository>(),
    sp.GetRequiredService<ITicketRepository>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IClock>(),
    businessSettings,
    ticketFactories.Values.ToList()));
// The classes the customer subsystem asks about tickets and surveys through its own boundary interfaces
// (07-thiet-ke-lop.md 6.2). Same UnitOfWork as the caller, so the survey of a check-out joins its transaction.
builder.Services.AddScoped<ISurveyRepository>(sp => new SurveyRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped<ISurveyScheduler>(sp => new SurveyScheduler(sp.GetRequiredService<ISurveyRepository>()));
builder.Services.AddScoped<ITicketQuery>(sp => new TicketQuery(
    sp.GetRequiredService<ITicketRepository>(), ticketFactories));
builder.Services.AddScoped<ICustomerCareStats>(sp => new CustomerCareStats(
    sp.GetRequiredService<ITicketRepository>(), sp.GetRequiredService<ISurveyRepository>()));
builder.Services.AddScoped<IEmployeeDirectory>(sp => new EmployeeDirectory(sp.GetRequiredService<IEmployeeRepository>()));
// UC02-UC04 (frm102-frm104). ICustomerDirectory, IStayLookup and the observers come from the [TV2] block; the
// container resolves them per request, so the order of the lines does not matter. GetServices keeps the
// registration order: goodwill points first, then the interaction line (L2).
builder.Services.AddScoped(sp => new TicketService(
    sp.GetRequiredService<ITicketRepository>(),
    sp.GetRequiredService<IEmployeeRepository>(),
    sp.GetRequiredService<IDepartmentRepository>(),
    ticketFactories,
    sp.GetServices<ITicketObserver>(),
    sp.GetRequiredService<ICustomerDirectory>(),
    sp.GetRequiredService<IStayLookup>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IClock>(),
    businessSettings));
// UC05 (frm105) and the satisfaction tile of frm001.
builder.Services.AddScoped<ISurveyCriterionRepository>(sp =>
    new SurveyCriterionRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped(sp => new SurveyService(
    sp.GetRequiredService<ISurveyRepository>(),
    sp.GetRequiredService<ISurveyCriterionRepository>(),
    sp.GetRequiredService<IStayLookup>(),
    sp.GetRequiredService<ICustomerDirectory>(),
    sp.GetRequiredService<IEmployeeRepository>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IClock>()));
// UC06 (frm106): R1, R2. The ticket types give the names and the order of the R2 lines by type.
builder.Services.AddScoped<ICustomerCareReportQuery>(sp =>
    new CustomerCareReportQuery(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped(sp => new CustomerCareReportService(
    sp.GetRequiredService<ICustomerCareReportQuery>(),
    sp.GetRequiredService<ICustomerDirectory>(),
    ticketFactories.Values.ToList(),
    sp.GetRequiredService<IClock>()));
// --- [TV1] end ---

// --- [TV1] Login cookie and [Authorize] (09-giao-dien.md 2.1; 04-quy-tac.md 1.3) ---
// HttpContext.Items key of a database error met while reloading the employee (see OnValidatePrincipal).
object actorLoadFailureKey = new();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Not logged in: redirected here with ?ReturnUrl=. The same page logs out (handler Logout).
        options.LoginPath = "/frm000_login";
        options.LogoutPath = "/frm000_login";
        // Scripts cannot read the cookie, and no other site can make the browser send it.
        // Secure stays at its default (only over HTTPS): the app runs over HTTP on localhost.
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        // The cookie holds only the employee Id. Every request reloads the employee, so a locked account
        // or a changed role takes effect at once instead of when the cookie expires.
        options.Events.OnValidatePrincipal = async context =>
        {
            string? idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            Employee? actor;
            try
            {
                actor = int.TryParse(idText, NumberStyles.None, CultureInfo.InvariantCulture, out int id)
                    ? context.HttpContext.RequestServices.GetRequiredService<IEmployeeRepository>().FindById(id)
                    : null;
            }
            catch (DataAccessException exception)
            {
                // Not thrown from here: the cookie handler keeps this result for the whole request, and
                // UseExceptionHandler's replay on /Error would get the same exception again and give up
                // (an empty 500 page, nothing in logs/error.log). The request goes on anonymous, the cookie
                // is kept (the user did nothing wrong), and the middleware after UseAuthentication throws it.
                context.RejectPrincipal();
                context.HttpContext.Items[actorLoadFailureKey] = exception;
                return;
            }

            if (actor is null || !actor.IsActive)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            context.HttpContext.SetActor(actor);
        };
    });
// Every page needs a login except the login page itself and the error page. This is the second barrier;
// the services still call actor.EnsureCan...().
builder.Services.Configure<RazorPagesOptions>(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/frm000_login");
    options.Conventions.AllowAnonymousToPage("/Error");
});
// --- [TV1] end ---

// --- [TV2] Reward catalogue (frm204, UC09) ---
builder.Services.AddScoped<ICustomerRepository>(sp => new CustomerRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped<IPointTransactionRepository>(sp =>
    new PointTransactionRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped<IRewardRepository>(sp => new RewardRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped<IRewardRedemptionRepository>(sp =>
    new RewardRedemptionRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped(sp => new LoyaltyService(
    sp.GetRequiredService<IRewardRepository>(),
    sp.GetRequiredService<IRewardRedemptionRepository>(),
    sp.GetRequiredService<IPointTransactionRepository>(),
    sp.GetRequiredService<ICustomerRepository>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IClock>()));
// A number field that cannot be read (decimals, too large) gets a Vietnamese message next to it, on every page.
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (value, _) => $"Giá trị \"{value}\" không hợp lệ."));
// --- [TV2] end ---

// --- [TV2] Room catalogue, stays and hotel services (frm202, UC08) ---
builder.Services.AddScoped<IRoomRepository>(sp => new RoomRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped<IBookingRepository>(sp => new BookingRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped<IInteractionRepository>(sp =>
    new InteractionRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped(sp => new StayService(
    sp.GetRequiredService<IRoomRepository>(),
    sp.GetRequiredService<IBookingRepository>(),
    sp.GetRequiredService<ICustomerRepository>(),
    sp.GetRequiredService<IPointTransactionRepository>(),
    sp.GetRequiredService<IInteractionRepository>(),
    sp.GetRequiredService<ISurveyScheduler>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IClock>()));
// frm001 renders each block separately. Read each set of figures once, on first use in this request.
builder.Services.AddScoped(sp => new Lazy<StayHomeStats>(sp.GetRequiredService<StayService>().GetHomeStats));
builder.Services.AddScoped(sp => new Lazy<CustomerHomeStats>(sp.GetRequiredService<LoyaltyService>().GetHomeStats));

builder.Services.AddScoped<IHotelServiceRepository>(sp =>
    new HotelServiceRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped(sp => new HotelServiceService(
    sp.GetRequiredService<IHotelServiceRepository>(),
    sp.GetRequiredService<IBookingRepository>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IClock>()));
// --- [TV2] end ---

// --- [TV2] What the ticket subsystem asks of the customer subsystem (07-thiet-ke-lop.md 5.2, step 2) ---
// On the repositories above, which use the request's UnitOfWork: what an observer writes joins the caller's transaction.
// The questions about customers and stays (L1, R2).
builder.Services.AddScoped<ICustomerDirectory>(sp => new CustomerDirectory(sp.GetRequiredService<ICustomerRepository>()));
builder.Services.AddScoped<IStayLookup>(sp => new StayLookup(
    sp.GetRequiredService<IRoomRepository>(), sp.GetRequiredService<IBookingRepository>()));
// Observers of the ticket state changes (Observer, L2): the ticket service takes every ITicketObserver registered
// here, in this order. A new reaction is one class and one line.
builder.Services.AddScoped<ITicketObserver>(sp => new GoodwillPointsObserver(
    sp.GetRequiredService<ICustomerRepository>(), sp.GetRequiredService<IPointTransactionRepository>()));
builder.Services.AddScoped<ITicketObserver>(sp =>
    new InteractionLogger(sp.GetRequiredService<IInteractionRepository>()));
// --- [TV2] end ---

// --- [TV2] Excel export of the report pages (07-thiet-ke-lop.md 5.2) ---
// One object for all requests: the exporter keeps no state.
builder.Services.AddSingleton<IReportExporter>(new ExcelReportExporter());
// --- [TV2] end ---

// --- [TV2] Customer reports and 360 dashboard (frm207, UC11) ---
// The table of care segments (Strategy, 07-thiet-ke-lop.md 7.2): adding a segment is one class and one line here.
builder.Services.AddSingleton<IReadOnlyList<ISegmentStrategy>>(new ISegmentStrategy[]
{
    new VipSegment(),
    // Read once; a missing key reads as 0, which the segment refuses, so the app does not start with it.
    new LapsedGuestSegment(builder.Configuration.GetValue<int>("Business:LapsedDays")),
    new BirthdayMonthSegment(),
});
builder.Services.AddScoped<ICampaignRepository>(sp => new CampaignRepository(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped<ICustomerReportQuery>(sp => new CustomerReportQuery(sp.GetRequiredService<UnitOfWork>()));
builder.Services.AddScoped(sp => new CustomerReportService(
    sp.GetRequiredService<ICustomerReportQuery>(), sp.GetRequiredService<ICampaignRepository>()));
// ICustomerCareStats, the figures of the ticket subsystem (L6), is registered in the TV1 block above.
builder.Services.AddScoped(sp => new DashboardService(
    sp.GetRequiredService<ICustomerReportQuery>(), sp.GetRequiredService<ICustomerCareStats>()));
// --- [TV2] end ---

// --- [TV2] Customer records and 360 profile (frm201, UC07) ---
// Needs IEmployeeDirectory, the employee names of the ticket subsystem; its line belongs to the TV1 block above.
builder.Services.AddScoped(sp => new CustomerService(
    sp.GetRequiredService<ICustomerRepository>(),
    sp.GetRequiredService<IBookingRepository>(),
    sp.GetRequiredService<ICampaignRepository>(),
    sp.GetRequiredService<IInteractionRepository>(),
    sp.GetRequiredService<IPointTransactionRepository>(),
    sp.GetRequiredService<ITicketQuery>(),
    sp.GetRequiredService<IEmployeeDirectory>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IClock>()));
// --- [TV2] end ---

// --- [TV2] Care campaigns (frm206, UC10) ---
// The Context of the Strategy: it gets the segment table registered above. IEmployeeDirectory as for frm201.
builder.Services.AddScoped(sp => new CampaignService(
    sp.GetRequiredService<IReadOnlyList<ISegmentStrategy>>(),
    sp.GetRequiredService<ICampaignRepository>(),
    sp.GetRequiredService<ICustomerRepository>(),
    sp.GetRequiredService<ITicketQuery>(),
    sp.GetRequiredService<IEmployeeDirectory>(),
    sp.GetRequiredService<IUnitOfWork>(),
    sp.GetRequiredService<IClock>()));
// --- [TV2] end ---

var app = builder.Build();

// --- [TV1] Error page for every environment: no stack trace on screen, details go to logs/error.log ---
app.UseExceptionHandler("/Error");
// --- [TV1] end ---
app.UseRouting();
// --- [TV1] After routing (authorization reads the page's endpoint), before the endpoints run ---
app.UseAuthentication();
// A database error while reloading the employee is thrown here, in the normal pipeline, so
// UseExceptionHandler shows the error page and the page logs it. The key is removed first: the replay on
// /Error goes through here again and must not throw a second time.
app.Use(async (context, next) =>
{
    if (context.Items.Remove(actorLoadFailureKey, out object? failure))
    {
        ExceptionDispatchInfo.Throw((Exception)failure!);
    }

    await next(context);
});
app.UseAuthorization();
// --- [TV1] end ---
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
