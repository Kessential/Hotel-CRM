using System.Globalization;
using HotelCRM.BLL.Reporting;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F4.2 / UC06: the customer care reports (<c>09-giao-dien.md</c> 3.8), R1 performance of the agents and R2 tickets
/// and SLA by type, month and tier, with a stacked chart and two Excel downloads. Only the administrator and the
/// manager may open it; the service checks again.
/// </summary>
public sealed class frm106_bc_customer_careModel : PageModel
{
    private const string TotalLabel = "Tổng";
    private const string ExcelType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly CustomerCareReportService _reports;
    private readonly IReportExporter _exporter;
    private readonly IClock _clock;
    private readonly TicketService _tickets;

    /// <summary>
    /// Creates the page on the request's report service, the exporter of TV2, the clock, and the ticket service
    /// for the agents frm103 can filter on.
    /// </summary>
    public frm106_bc_customer_careModel(CustomerCareReportService reports, IReportExporter exporter, IClock clock,
        TicketService tickets)
    {
        _reports = reports;
        _exporter = exporter;
        _clock = clock;
        _tickets = tickets;
    }

    /// <summary>First day of creation; empty means the first day of last month.</summary>
    [BindProperty(SupportsGet = true, Name = "from")]
    public DateTime? From { get; set; }

    /// <summary>Last day of creation, included; empty means today.</summary>
    [BindProperty(SupportsGet = true, Name = "to")]
    public DateTime? To { get; set; }

    /// <summary>R1 lines; null when the dates are wrong.</summary>
    public IReadOnlyList<AgentPerformanceRow>? Agents { get; private set; }

    /// <summary>
    /// Agents the "Nhân viên" filter of frm103 lists (the active ones). R1 also lists locked agents who still hold
    /// tickets in the range; their name gets no link, as frm103 could not show them as the chosen filter (review of PR #104).
    /// </summary>
    public IReadOnlySet<int> LinkedAgentIds { get; private set; } = new HashSet<int>();

    /// <summary>R2; null when the dates are wrong.</summary>
    public TicketSlaReport? Sla { get; private set; }

    /// <summary>
    /// Total line of R1. Its mean handling time is over every resolved ticket (each agent's mean weighted by their
    /// resolved count), not a mean of the agents' means.
    /// </summary>
    public AgentPerformanceRow AgentTotal
    {
        get
        {
            int resolved = Agents!.Sum(row => row.ResolvedCount);
            decimal hours = Agents!.Sum(row => (row.AverageHours ?? 0m) * row.ResolvedCount);
            return new AgentPerformanceRow(
                0,
                TotalLabel,
                "",
                Agents!.Sum(row => row.AssignedCount),
                resolved,
                resolved == 0 ? null : hours / resolved,
                Agents!.Sum(row => row.LateCount));
        }
    }

    /// <summary>
    /// R1 drill-down: frm103 filtered on the agent and the report's dates, the tickets behind the row's figures.
    /// </summary>
    public static string TicketsOf(int agentId, DateTime? from, DateTime? to)
    {
        var query = new Dictionary<string, string?>
        {
            ["agent"] = agentId.ToString(CultureInfo.InvariantCulture),
            ["from"] = from?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["to"] = to?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        };
        return QueryHelpers.AddQueryString("/frm103_nv_ticket_search", query);
    }

    /// <summary>
    /// The stacked chart of R2 by type. The series follow the tone order the shared chart checked for colour-blind
    /// readers (Success, Warning, Info, Danger).
    /// </summary>
    public Chart SlaChart
    {
        get
        {
            IReadOnlyList<SlaGroupRow> rows = Sla!.ByType;
            return new Chart("Phiếu yêu cầu theo loại và SLA", "Loại phiếu", ChartKind.StackedBar,
                rows.Select(row => row.Label).ToList(),
                [
                    new ChartSeries("Giải quyết đúng hạn", rows.Select(row => (decimal)row.ResolvedOnTime).ToList(), Tone.Success),
                    new ChartSeries("Đang mở, quá hạn", rows.Select(row => (decimal)row.OpenOverdue).ToList(), Tone.Warning),
                    new ChartSeries("Đang mở, còn hạn", rows.Select(row => (decimal)row.OpenOnTime).ToList(), Tone.Info),
                    new ChartSeries("Giải quyết trễ", rows.Select(row => (decimal)row.ResolvedLate).ToList(), Tone.Danger),
                ]);
        }
    }

    /// <summary>Mean handling time in hours with one decimal, "3,9"; "—" when nothing is resolved.</summary>
    public static string Hours(decimal? hours)
    {
        return hours is { } value ? value.ToString("0.0", CultureInfo.GetCultureInfo("vi-VN")) : "—";
    }

    /// <summary>Both reports for the range. A refusal goes back to the home page with the toast.</summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, () =>
        {
            Load();
            return Page();
        }, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>"Xuất Excel R1" → <see cref="IReportExporter.Export"/>: one worksheet with the total line.</summary>
    public IActionResult OnGetExportR1()
    {
        return ErrorHandler.Run(this, () =>
        {
            Load();
            return ModelState.IsValid ? Download([AgentTable()], "hieu-suat-cskh") : Page();
        }, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>"Xuất Excel R2" → <see cref="IReportExporter.Export"/>: three worksheets, by type, month and tier.</summary>
    public IActionResult OnGetExportR2()
    {
        return ErrorHandler.Run(this, () =>
        {
            Load();
            return ModelState.IsValid
                ? Download([SlaTypeTable(), SlaGroupTable("Phiếu yêu cầu theo tháng", "Tháng", Sla!.ByMonth),
                    SlaGroupTable("Phiếu yêu cầu theo hạng khách", "Hạng", Sla!.ByTier)], "phieu-yeu-cau-sla")
                : Page();
        }, () => RedirectToPage("/frm001_main"));
    }

    private void Load()
    {
        Employee actor = HttpContext.GetActor();
        // Checked here too: with wrong dates no service is called, and the page must still be refused.
        actor.EnsureCanViewReports();

        DateTime today = _clock.Now.Date;
        From ??= new DateTime(today.Year, today.Month, 1).AddMonths(-1);
        To ??= today;
        if (To < From)
        {
            ModelState.AddModelError(nameof(To), "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
            return;
        }

        Agents = _reports.GetAgentPerformance(actor, From.Value, To.Value);
        LinkedAgentIds = _tickets.GetAgentLoads().Select(agent => agent.AgentId).ToHashSet();
        Sla = _reports.GetTicketSla(actor, From.Value, To.Value);
    }

    private FileContentResult Download(IReadOnlyList<ReportTable> tables, string name)
    {
        using var file = new MemoryStream();
        _exporter.Export(tables, file);
        return File(file.ToArray(), ExcelType,
            $"{name}-{_clock.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.xlsx");
    }

    private string RangeText()
    {
        return $"Ngày lập phiếu: từ {Fmt.Date(From!.Value)} đến {Fmt.Date(To!.Value)}";
    }

    private ReportTable AgentTable()
    {
        static IReadOnlyList<object?> Values(AgentPerformanceRow row) =>
            [row.FullName, row.DepartmentName, row.AssignedCount, row.ResolvedCount, row.AverageHours, row.LateCount];

        AgentPerformanceRow total = AgentTotal;
        return new ReportTable(
            "Hiệu suất nhân viên CSKH",
            RangeText(),
            _clock.Now,
            [
                new ReportColumn("Nhân viên", ReportColumnKind.Text),
                new ReportColumn("Phòng ban", ReportColumnKind.Text),
                new ReportColumn("Được giao", ReportColumnKind.Number),
                new ReportColumn("Đã giải quyết", ReportColumnKind.Number),
                new ReportColumn("Giờ xử lý TB", ReportColumnKind.Number),
                new ReportColumn("Trễ SLA", ReportColumnKind.Number),
            ],
            Agents!.Select(Values).ToList(),
            [total.FullName, null, total.AssignedCount, total.ResolvedCount, total.AverageHours, total.LateCount]);
    }

    private ReportTable SlaTypeTable()
    {
        static IReadOnlyList<object?> Values(SlaGroupRow row) =>
        [
            row.Label, row.TicketCount, row.ResolvedOnTime, row.ResolvedLate, row.OpenOnTime, row.OpenOverdue,
            row.LateCount, row.LateRate,
        ];

        return new ReportTable(
            "Phiếu yêu cầu theo loại",
            RangeText(),
            _clock.Now,
            [
                new ReportColumn("Loại", ReportColumnKind.Text),
                new ReportColumn("Số phiếu", ReportColumnKind.Number),
                new ReportColumn("Giải quyết đúng hạn", ReportColumnKind.Number),
                new ReportColumn("Giải quyết trễ", ReportColumnKind.Number),
                new ReportColumn("Đang mở, còn hạn", ReportColumnKind.Number),
                new ReportColumn("Đang mở, quá hạn", ReportColumnKind.Number),
                new ReportColumn("Trễ SLA", ReportColumnKind.Number),
                new ReportColumn("Tỷ lệ trễ", ReportColumnKind.Percent),
            ],
            Sla!.ByType.Select(Values).ToList(),
            Values(Sla.Total));
    }

    private ReportTable SlaGroupTable(string title, string label, IReadOnlyList<SlaGroupRow> rows)
    {
        static IReadOnlyList<object?> Values(SlaGroupRow row) => [row.Label, row.TicketCount, row.LateCount, row.LateRate];

        return new ReportTable(
            title,
            RangeText(),
            _clock.Now,
            [
                new ReportColumn(label, ReportColumnKind.Text),
                new ReportColumn("Số phiếu", ReportColumnKind.Number),
                new ReportColumn("Trễ SLA", ReportColumnKind.Number),
                new ReportColumn("Tỷ lệ trễ", ReportColumnKind.Percent),
            ],
            rows.Select(Values).ToList(),
            Values(Sla!.Total));
    }
}
