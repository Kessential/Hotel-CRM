using HotelCRM.Business.Reporting;
using HotelCRM.Business.Services;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// frm207 "Báo cáo & dashboard 360" (F8.2, UC11): R3 customers by tier with a chart, R4 campaign results with
/// a chart, R5 one line per customer with TV1's ticket and survey figures (L6).
/// </summary>
public sealed class frm207_bc_customer_360Model : PageModel
{
    private readonly CustomerReportService _reports;
    private readonly DashboardService _dashboard;

    /// <summary>The services come from Program.cs (Composition Root).</summary>
    public frm207_bc_customer_360Model(CustomerReportService reports, DashboardService dashboard)
    {
        _reports = reports;
        _dashboard = dashboard;
    }

    /// <summary>R3 rows, lowest tier first.</summary>
    public IReadOnlyList<TierReportRow> Tiers { get; private set; } = [];

    /// <summary>R4 lines, newest campaign first.</summary>
    public IReadOnlyList<CampaignReportLine> Campaigns { get; private set; } = [];

    /// <summary>R5 rows and total.</summary>
    public Dashboard360 Dashboard { get; private set; } = null!;

    /// <summary>R3 chart: spending per tier in millions of VND.</summary>
    public ChartSpec TierChart { get; private set; } = null!;

    /// <summary>R4 chart: response rate per campaign in percent.</summary>
    public ChartSpec CampaignChart { get; private set; } = null!;

    /// <summary>Overall response rate of every campaign: responses / targets.</summary>
    public decimal OverallResponseRate { get; private set; }

    /// <summary>Reads the three reports and turns two of them into chart data.</summary>
    public void OnGet()
    {
        Tiers = _reports.GetTierReport();
        Campaigns = _reports.GetCampaignReport();
        Dashboard = _dashboard.GetDashboard();

        int targets = Campaigns.Sum(c => c.Targets);
        OverallResponseRate = targets == 0 ? 0m : (decimal)Campaigns.Sum(c => c.Responses) / targets;

        TierChart = new ChartSpec(
            Tiers.Select(t => MembershipTier.FromName(t.TierName).DisplayName).ToList(),
            Tiers.Select(t => Math.Round(t.TotalSpent / 1_000_000m, 1)).ToList(),
            "Chi tiêu", " triệu đ");
        CampaignChart = new ChartSpec(
            Campaigns.Select(c => ShortLabel(c.Name)).ToList(),
            Campaigns.Select(c => Math.Round(c.ResponseRate * 100m)).ToList(),
            "Tỷ lệ phản hồi", "%", Horizontal: true, Max: 100m);
    }

    /// <summary>Chart axis labels have little room: long campaign names are cut to 26 characters.</summary>
    private static string ShortLabel(string name)
    {
        return name.Length <= 26 ? name : name[..25] + "…";
    }
}
