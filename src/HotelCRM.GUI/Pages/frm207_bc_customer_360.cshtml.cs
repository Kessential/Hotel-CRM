using System.Globalization;
using HotelCRM.BLL.Reporting;
using HotelCRM.BLL.Segments;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F8.2 / UC11: the three reports on customers, one per tab (09-giao-dien.md 4.9): R3 customers by tier, R4 effect
/// of the care campaigns, R5 the 360 dashboard. Each tab has its filters, a total line and an Excel download.
/// Only the administrator and the manager may open it.
/// </summary>
/// <remarks>
/// The tab and its filters travel in the address, so a tab loads only its own report and the download gives the
/// rows of the filters on screen.
/// </remarks>
public sealed class frm207_bc_customer_360Model : PageModel
{
    /// <summary>Tab "Theo hạng" (R3), the one shown when the address names none.</summary>
    public const string TierTab = "tier";

    /// <summary>Tab "Chương trình" (R4).</summary>
    public const string CampaignTab = "campaign";

    /// <summary>Tab "Khách hàng 360" (R5).</summary>
    public const string CustomerTab = "customer";

    private const string TotalLabel = "Tổng";
    private const string ExcelType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly StringComparer VietnameseOrder =
        StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true);

    // The sortable columns of R5; a key of the address that is not listed here keeps the order of the service.
    private static readonly Dictionary<string, Func<IEnumerable<DashboardRow>, bool, IEnumerable<DashboardRow>>> Sorts =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [nameof(DashboardRow.CustomerId)] = By(row => row.CustomerId),
            [nameof(DashboardRow.FullName)] = By(row => row.FullName, VietnameseOrder),
            [nameof(DashboardRow.StayCount)] = By(row => row.StayCount),
            [nameof(DashboardRow.TotalSpent)] = By(row => row.TotalSpent),
            [nameof(DashboardRow.TicketCount)] = By(row => row.TicketCount),
            [nameof(DashboardRow.ComplaintCount)] = By(row => row.ComplaintCount),
            [nameof(DashboardRow.Satisfaction)] = By(row => row.Satisfaction),
        };

    private readonly CustomerReportService _reports;
    private readonly DashboardService _dashboard;
    private readonly IReadOnlyList<ISegmentStrategy> _segments;
    private readonly IReportExporter _exporter;
    private readonly IClock _clock;

    /// <summary>Creates the page on the report services, the registered segments and the exporter.</summary>
    public frm207_bc_customer_360Model(
        CustomerReportService reports,
        DashboardService dashboard,
        IReadOnlyList<ISegmentStrategy> segments,
        IReportExporter exporter,
        IClock clock)
    {
        _reports = reports;
        _dashboard = dashboard;
        _segments = segments;
        _exporter = exporter;
        _clock = clock;
    }

    /// <summary>Tab of the address.</summary>
    [BindProperty(SupportsGet = true, Name = "tab")]
    public string? RequestedTab { get; set; }

    /// <summary>R3 and R4 filter: first day of the range.</summary>
    [BindProperty(SupportsGet = true, Name = "from")]
    public DateTime? From { get; set; }

    /// <summary>R3 and R4 filter: last day of the range, included.</summary>
    [BindProperty(SupportsGet = true, Name = "to")]
    public DateTime? To { get; set; }

    /// <summary>R5 filter: part of a name, phone or email.</summary>
    [BindProperty(SupportsGet = true, Name = "keyword")]
    public string? Keyword { get; set; }

    /// <summary>R5 filter: one tier name.</summary>
    [BindProperty(SupportsGet = true, Name = "tier")]
    public string? TierName { get; set; }

    /// <summary>Tab to show; an unknown name shows the first one.</summary>
    public string Tab => RequestedTab is CampaignTab or CustomerTab ? RequestedTab : TierTab;

    /// <summary>Rows of R3; null on another tab or when the filters are wrong.</summary>
    public IReadOnlyList<TierReportRow>? Tiers { get; private set; }

    /// <summary>Total line of R3.</summary>
    public TierReportRow TierTotal => new(
        TotalLabel,
        Tiers!.Sum(row => row.CustomerCount),
        Tiers!.Sum(row => row.TotalSpent),
        Tiers!.Sum(row => row.PointsEarned),
        Tiers!.Sum(row => row.PointsRedeemed));

    /// <summary>Rows of R4; null on another tab or when the filters are wrong.</summary>
    public IReadOnlyList<CampaignReportRow>? Campaigns { get; private set; }

    /// <summary>
    /// Total line of R4: the counts added up, so its rates are those over all targets, not a mean of the row rates.
    /// A customer in two campaigns counts twice.
    /// </summary>
    public CampaignReportRow CampaignTotal => new(
        0,
        TotalLabel,
        "",
        default,
        default,
        Campaigns!.Sum(row => row.TargetCount),
        Campaigns!.Sum(row => row.ResponseCount),
        Campaigns!.Sum(row => row.InterestedCount),
        Campaigns!.Sum(row => row.BookedCount));

    /// <summary>R5 with its total line over every matching customer; null on another tab.</summary>
    public CustomerDashboard? Dashboard { get; private set; }

    /// <summary>The page of R5 rows on screen.</summary>
    public PagedResult<DashboardRow>? CustomerPage { get; private set; }

    /// <summary>Every tier name, lowest first, for the R5 filter.</summary>
    public static IEnumerable<string> TierNames
    {
        get
        {
            for (MembershipTier? tier = new StandardTier(); tier is not null; tier = tier.Next())
            {
                yield return tier.Name;
            }
        }
    }

    /// <summary>R3 chart: customers per tier.</summary>
    public Chart CustomerCountChart => TierChart("Số khách theo hạng", "Số khách", row => row.CustomerCount);

    /// <summary>R3 chart: spending per tier. A second chart, since the unit differs.</summary>
    public Chart SpendingChart => TierChart("Tổng chi tiêu theo hạng (đ)", "Tổng chi tiêu (đ)", row => row.TotalSpent);

    /// <summary>Name of a segment code; a campaign of a segment no longer registered shows its code.</summary>
    public string SegmentName(string code)
    {
        return _segments.FirstOrDefault(segment => segment.Code == code)?.DisplayName ?? code;
    }

    /// <summary>The report of the tab. A refusal goes back to the home page with the toast.</summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, () =>
        {
            Load();
            return TableQuery.PastLastPage(Request, CustomerPage) ?? Page();
        }, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>"Xuất Excel" → <see cref="IReportExporter.Export"/>: every row of the filters, with the total line.</summary>
    public IActionResult OnGetExport()
    {
        return ErrorHandler.Run(this, () =>
        {
            Load();
            if (!ModelState.IsValid)
            {
                // The wrong filter is shown next to its field.
                return Page();
            }

            (ReportTable table, string fileName) = Tab switch
            {
                CampaignTab => (CampaignTable(), "hieu-qua-chuong-trinh"),
                CustomerTab => (CustomerTable(), "khach-hang-360"),
                _ => (TierTable(), "khach-theo-hang"),
            };
            using var file = new MemoryStream();
            _exporter.Export([table], file);
            return File(file.ToArray(), ExcelType,
                $"{fileName}-{_clock.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.xlsx");
        }, () => RedirectToPage("/frm001_main"));
    }

    private void Load()
    {
        Employee actor = HttpContext.GetActor();
        // Checked here too: with a wrong filter no service is called.
        actor.EnsureCanViewReports();

        // The page-side check of the range (09-giao-dien.md 4.9).
        if (From is { } from && To is { } to && to.Date < from.Date)
        {
            ModelState.AddModelError("to", "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
        }

        if (!ModelState.IsValid)
        {
            return;
        }

        if (Tab == CampaignTab)
        {
            Campaigns = _reports.GetCampaignReport(actor, From, To);
        }
        else if (Tab == CustomerTab)
        {
            Dashboard = _dashboard.GetDashboard(actor, Keyword, TierName);
            CustomerPage = PageOf(Dashboard.Rows, TableQuery.Read(Request));
        }
        else
        {
            Tiers = _reports.GetTierReport(actor, From, To);
        }
    }

    // The dashboard is one report with a total line over all of it, so it is sorted and cut into pages here.
    private static PagedResult<DashboardRow> PageOf(IReadOnlyList<DashboardRow> rows, PageRequest page)
    {
        IEnumerable<DashboardRow> sorted = page.Sort is not null && Sorts.TryGetValue(page.Sort, out var sort)
            ? sort(rows, page.Descending)
            : rows;
        return new PagedResult<DashboardRow>(sorted.Skip(page.Skip).Take(page.Size).ToList(), rows.Count, page);
    }

    private static Func<IEnumerable<DashboardRow>, bool, IEnumerable<DashboardRow>> By<TKey>(
        Func<DashboardRow, TKey> key, IComparer<TKey>? order = null)
    {
        return (rows, descending) => descending ? rows.OrderByDescending(key, order) : rows.OrderBy(key, order);
    }

    private Chart TierChart(string title, string series, Func<TierReportRow, decimal> value)
    {
        return new Chart(title, "Hạng", ChartKind.Bar,
            Tiers!.Select(row => row.TierName).ToList(),
            [new ChartSeries(series, Tiers!.Select(value).ToList())]);
    }

    private ReportTable TierTable()
    {
        IReadOnlyList<object?> Values(TierReportRow row) =>
            [row.TierName, row.CustomerCount, row.TotalSpent, row.PointsEarned, row.PointsRedeemed];

        return new ReportTable(
            "Khách theo hạng",
            RangeText("Ngày trả phòng"),
            _clock.Now,
            [
                new ReportColumn("Hạng", ReportColumnKind.Text),
                new ReportColumn("Số khách", ReportColumnKind.Number),
                new ReportColumn("Tổng chi tiêu (đ)", ReportColumnKind.Money),
                new ReportColumn("Điểm đã tích", ReportColumnKind.Number),
                new ReportColumn("Điểm đã đổi", ReportColumnKind.Number),
            ],
            Tiers!.Select(Values).ToList(),
            Values(TierTotal));
    }

    private ReportTable CampaignTable()
    {
        IReadOnlyList<object?> Values(CampaignReportRow row, string? segment) =>
        [
            row.Name, segment, row.TargetCount, row.ResponseCount, row.InterestedCount, row.BookedCount,
            row.ResponseRate, row.BookingRate,
        ];

        return new ReportTable(
            "Hiệu quả chương trình chăm sóc",
            RangeText("Ngày bắt đầu"),
            _clock.Now,
            [
                new ReportColumn("Chương trình", ReportColumnKind.Text),
                new ReportColumn("Phân khúc", ReportColumnKind.Text),
                new ReportColumn("Số khách", ReportColumnKind.Number),
                new ReportColumn("Số phản hồi", ReportColumnKind.Number),
                new ReportColumn("Quan tâm", ReportColumnKind.Number),
                new ReportColumn("Đặt phòng", ReportColumnKind.Number),
                new ReportColumn("Tỷ lệ phản hồi", ReportColumnKind.Percent),
                new ReportColumn("Tỷ lệ đặt phòng", ReportColumnKind.Percent),
            ],
            Campaigns!.Select(row => Values(row, SegmentName(row.SegmentCode))).ToList(),
            Values(CampaignTotal, null));
    }

    private ReportTable CustomerTable()
    {
        CustomerDashboard dashboard = Dashboard!;
        var filters = new List<string>();
        if (!string.IsNullOrWhiteSpace(Keyword))
        {
            filters.Add($"Từ khóa: {Keyword.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(TierName))
        {
            filters.Add($"Hạng: {TierName.Trim()}");
        }

        return new ReportTable(
            "Dashboard khách hàng 360",
            filters.Count == 0 ? "Tất cả khách hàng" : string.Join(" · ", filters),
            _clock.Now,
            [
                new ReportColumn("Mã KH", ReportColumnKind.Number),
                new ReportColumn("Họ tên", ReportColumnKind.Text),
                new ReportColumn("Hạng", ReportColumnKind.Text),
                new ReportColumn("Số lần ở", ReportColumnKind.Number),
                new ReportColumn("Tổng chi tiêu (đ)", ReportColumnKind.Money),
                new ReportColumn("Số phiếu yêu cầu", ReportColumnKind.Number),
                new ReportColumn("Số khiếu nại", ReportColumnKind.Number),
                new ReportColumn("Điểm hài lòng TB", ReportColumnKind.Number),
            ],
            dashboard.Rows
                .Select(row => (IReadOnlyList<object?>)
                [
                    row.CustomerId, row.FullName, row.TierName, row.StayCount, row.TotalSpent, row.TicketCount,
                    row.ComplaintCount, row.Satisfaction,
                ])
                .ToList(),
            [
                TotalLabel, null, null, dashboard.TotalStayCount, dashboard.TotalSpent, dashboard.TotalTicketCount,
                dashboard.TotalComplaintCount, dashboard.TotalSatisfaction,
            ]);
    }

    private string RangeText(string what)
    {
        if (From is null && To is null)
        {
            return $"{what}: tất cả";
        }

        string from = From is { } first ? $" từ {Fmt.Date(first)}" : "";
        string to = To is { } last ? $" đến {Fmt.Date(last)}" : "";
        return $"{what}:{from}{to}";
    }
}
