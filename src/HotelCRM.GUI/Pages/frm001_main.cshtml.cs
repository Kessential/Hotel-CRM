using System.Globalization;
using HotelCRM.BLL.Factories;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Surveys;
using HotelCRM.Domain.Tickets;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// Home page (09-giao-dien.md 2.2). It only puts the blocks of the two subsystems together: the greeting line, the
/// three customer care tiles, "Việc cần làm" and the chart of tickets by type (TV1); the customer blocks are the
/// view component <c>CustomerHome</c> of TV2, placed by the .cshtml. Every role sees the figures: they are counts
/// for the day's work, not reports (no filter, no Excel), so Q6 does not restrict them.
/// </summary>
public sealed class frm001_mainModel : PageModel
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    private readonly TicketService _tickets;
    private readonly SurveyService _surveys;
    private readonly IClock _clock;

    /// <summary>Creates the page with the two customer care services and the app clock, the only source of "now".</summary>
    public frm001_mainModel(TicketService tickets, SurveyService surveys, IClock clock)
    {
        _tickets = tickets;
        _surveys = surveys;
        _clock = clock;
    }

    /// <summary>"Chào buổi sáng, Nguyễn Văn A": the part of the day by the clock, then the full name.</summary>
    public string Greeting { get; private set; } = "";

    /// <summary>Today and the role, e.g. "Thứ Hai, 30/11/2026, vai trò Quản lý".</summary>
    public string DateAndRole { get; private set; } = "";

    /// <summary>The customer care tiles: tickets not closed, SLA met, mean satisfaction (last 30 days).</summary>
    public IReadOnlyList<StatTile> CareTiles { get; private set; } = [];

    /// <summary>"Việc cần làm": the tickets to act on, grouped by why they are listed, in the order of <see cref="TodoReason"/>.</summary>
    public IReadOnlyList<IGrouping<TodoReason, TodoTicketRow>> TodoGroups { get; private set; } = [];

    /// <summary>Surveys waiting for the customer's answers, the last line of "Việc cần làm" (every role).</summary>
    public int PendingSurveyCount { get; private set; }

    /// <summary>Doughnut "Phiếu yêu cầu theo loại": tickets of each kind, in every state.</summary>
    public Chart? TypeChart { get; private set; }

    /// <summary>Time the page was loaded, for the SLA labels of the to-do list.</summary>
    public DateTime Now { get; private set; }

    /// <summary>
    /// Builds the greeting and the customer care blocks for the logged-in employee. The home page has no parent
    /// page, so a refusal shows the page itself with the toast.
    /// </summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, BuildGreeting);
    }

    private IActionResult BuildGreeting()
    {
        Employee actor = HttpContext.GetActor();
        TicketHomeStats tickets = _tickets.GetHomeStats(actor);
        SurveyHomeStats surveys = _surveys.GetHomeStats(actor);
        CareTiles = CareTilesOf(tickets, surveys);
        // GetTodoList already orders by reason (stable), so GroupBy keeps that order and the deadline order inside.
        TodoGroups = _tickets.GetTodoList(actor).GroupBy(row => row.Reason).ToList();
        PendingSurveyCount = surveys.PendingCount;
        TypeChart = TypeChartOf(tickets);
        DateTime now = _clock.Now;
        Now = now;
        Greeting = $"Chào buổi {PartOfDay(now.Hour)}, {actor.FullName}";
        string weekday = Vietnamese.DateTimeFormat.GetDayName(now.DayOfWeek);
        DateAndRole = $"{weekday}, {Fmt.Date(now)}, vai trò {RoleNames.Of(actor.Role)}";
        return Page();
    }

    // 09-giao-dien.md 2.2: the overdue line turns red when a ticket is late; "—" when there is nothing to measure.
    private static IReadOnlyList<StatTile> CareTilesOf(TicketHomeStats tickets, SurveyHomeStats surveys)
    {
        string onTime = tickets.ResolvedCount == 0
            ? "—"
            : ((decimal)tickets.ResolvedOnTimeCount / tickets.ResolvedCount).ToString("0%", Vietnamese);
        string satisfaction = surveys.AverageScore is { } average ? average.ToString("0.0", Vietnamese) + "/5" : "—";
        return
        [
            // Every role sees the hotel's figures, while "Việc cần làm" is the employee's own: the hint says so.
            new StatTile("Phiếu yêu cầu chưa đóng", Fmt.Number(tickets.NotClosedCount),
                Note: $"{Fmt.Number(tickets.OverdueCount)} quá hạn SLA · cả khách sạn",
                NoteTone: tickets.OverdueCount > 0 ? Tone.Danger : Tone.Neutral),
            new StatTile("Đạt SLA (30 ngày)", onTime,
                Note: $"từ {Fmt.Number(tickets.ResolvedCount)} phiếu đã giải quyết"),
            new StatTile("Hài lòng trung bình (30 ngày)", satisfaction,
                Note: $"từ {Fmt.Number(surveys.SurveyCount)} phiếu · {Fmt.Number(surveys.PendingCount)} phiếu chờ khảo sát"),
        ];
    }

    /// <summary>Heading of a group of "Việc cần làm".</summary>
    public static string ReasonName(TodoReason reason) => reason switch
    {
        TodoReason.Assigned => "Phiếu của tôi chưa xong",
        TodoReason.Unassigned => "Chưa phân công",
        // Overdue tickets of the two groups above stay there, so this heading says which ones it holds.
        TodoReason.Overdue => "Quá hạn SLA, người khác đang giữ",
        _ => "Đã giải quyết, chờ đóng",
    };

    // One slice per registered ticket kind, in the order of the factories, so a kind without tickets shows 0
    // (the query leaves it out). The display name comes from the factory, never from a switch on the type key.
    private Chart TypeChartOf(TicketHomeStats stats)
    {
        IReadOnlyList<TicketFactory> types = _tickets.GetTicketTypes();
        return new Chart(
            "Phiếu yêu cầu theo loại", "Loại phiếu", ChartKind.Doughnut,
            types.Select(type => type.DisplayName).ToList(),
            [new ChartSeries("Số phiếu", types.Select(type => (decimal)stats.CountByType.GetValueOrDefault(type.TypeKey)).ToList())]);
    }

    // Morning until 11:59, afternoon until 17:59, evening after that.
    private static string PartOfDay(int hour) => hour switch
    {
        < 12 => "sáng",
        < 18 => "chiều",
        _ => "tối",
    };
}
