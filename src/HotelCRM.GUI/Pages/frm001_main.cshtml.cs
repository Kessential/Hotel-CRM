using System.Globalization;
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
/// Home page (09-giao-dien.md 2.2). It only puts the blocks of the two subsystems together: the greeting line and
/// the three customer care tiles (TV1); the customer blocks (TV2) come later. Every role sees the tiles: they are
/// counts for the day's work, not reports (no filter, no Excel), so Q6 does not restrict them.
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

    /// <summary>Today and the role, e.g. "30/11/2026 · vai trò Quản lý".</summary>
    public string DateAndRole { get; private set; } = "";

    /// <summary>The customer care tiles: tickets not closed, SLA met, mean satisfaction (last 30 days).</summary>
    public IReadOnlyList<StatTile> CareTiles { get; private set; } = [];

    /// <summary>
    /// Builds the greeting and the customer care tiles for the logged-in employee. The home page has no parent
    /// page, so a refusal shows the page itself with the toast.
    /// </summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, BuildGreeting);
    }

    private IActionResult BuildGreeting()
    {
        Employee actor = HttpContext.GetActor();
        CareTiles = CareTilesOf(_tickets.GetHomeStats(actor), _surveys.GetHomeStats(actor));
        DateTime now = _clock.Now;
        Greeting = $"Chào buổi {PartOfDay(now.Hour)}, {actor.FullName}";
        // Invariant culture: "/" in a format is the culture's date separator, "." on some machines.
        DateAndRole = $"{now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)} · vai trò {RoleNames.Of(actor.Role)}";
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
            new StatTile("Phiếu yêu cầu chưa đóng", Fmt.Number(tickets.NotClosedCount), "inbox",
                $"{Fmt.Number(tickets.OverdueCount)} phiếu quá hạn SLA",
                tickets.OverdueCount > 0 ? Tone.Danger : Tone.Neutral),
            new StatTile("Đạt SLA (30 ngày)", onTime, "stopwatch",
                $"từ {Fmt.Number(tickets.ResolvedCount)} phiếu đã giải quyết"),
            new StatTile("Hài lòng trung bình (30 ngày)", satisfaction, "emoji-smile",
                $"từ {Fmt.Number(surveys.SurveyCount)} phiếu · {Fmt.Number(surveys.PendingCount)} phiếu chờ khảo sát"),
        ];
    }

    // Morning until 11:59, afternoon until 17:59, evening after that.
    private static string PartOfDay(int hour) => hour switch
    {
        < 12 => "sáng",
        < 18 => "chiều",
        _ => "tối",
    };
}
