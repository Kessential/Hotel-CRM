// Composition Root of the web app. For now it only wires Razor Pages; the BLL/DAL objects are
// created here by hand (new ...) once they move to SQLite.
using System.Text.Encodings.Web;
using System.Text.Unicode;
using HotelCRM.Business.Segments;
using HotelCRM.Business.Services;
using HotelCRM.GUI.Demo;
using HotelCRM.GUI.Ui;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

// Razor escapes every non-ASCII letter as &#x...; by default. Allowing all Unicode ranges keeps
// Vietnamese text readable in the page source; <, >, & and quotes are still escaped (XSS stays blocked).
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// "/" opens the home page; every other page keeps its frm name as its URL (/frm201_dm_customer).
builder.Services.AddRazorPages(options => options.Conventions.AddPageRoute("/frm001_main", ""));

// Objects are created here by hand; the framework only hands them to the pages' constructors.
// TEMPORARY: one in-memory sample store behind TV2's pages until the SQLite tables exist (see Demo/).
SampleHotelData sample = new();
SampleRepositories sampleRepositories = new(sample);
builder.Services.AddSingleton(new CustomerService(new SampleCustomerProfileQuery(sample)));
// Settings are read once here and passed by constructor (no configuration singleton).
int lapsedDays = builder.Configuration.GetValue<int>("LapsedDays");
string uploadsRoot = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["UploadsFolder"] ?? "uploads");
RewardImageStore rewardImages = new(uploadsRoot);
builder.Services.AddSingleton(rewardImages);
List<Season> seasons = builder.Configuration.GetSection("Seasons:List").Get<List<Season>>() ?? [];
builder.Services.AddSingleton(new SeasonCalendar(seasons, builder.Configuration["Seasons:Active"]));

// Segment strategies (Strategy pattern): a new segment is one class plus one line here.
IReadOnlyList<ISegmentStrategy> segments = [new BirthdayMonthSegment(), new VipSegment(), new LapsedGuestSegment(lapsedDays)];
SampleCustomerReportQuery sampleReports = new(sample);
builder.Services.AddSingleton(new CustomerReportService(sampleReports, segments));
builder.Services.AddSingleton(new DashboardService(sampleReports, new SampleCustomerCareStats()));
builder.Services.AddSingleton(new LoyaltyService(sampleRepositories, sampleRepositories, sampleRepositories, sampleRepositories));
builder.Services.AddSingleton(new StayService(
    sampleRepositories, sampleRepositories, sampleRepositories, sampleRepositories, new SampleStayQuery(sample)));

var app = builder.Build();

// A 404 is shown inside the app (sidebar kept): "đang xây dựng" for a menu page not written yet, else "không tìm thấy".
app.UseStatusCodePagesWithReExecute("/frm999_not_found");
// Pictures uploaded on frm204 live outside wwwroot so a publish does not overwrite them.
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(uploadsRoot), RequestPath = "/uploads" });
app.UseRouting();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
