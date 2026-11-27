using HotelCRM.Domain.Customers.Queries;

namespace HotelCRM.Tests.Fakes;

/// <summary>Stand-in for the SQLite report query: returns the rows a test puts in, so services run without a database.</summary>
internal sealed class FakeCustomerReportQuery : ICustomerReportQuery
{
    /// <summary>Rows returned by <see cref="GetTierReport"/>.</summary>
    public List<TierReportRow> Tiers { get; } = new();

    /// <summary>Rows returned by <see cref="GetCampaignReport"/>.</summary>
    public List<CampaignReportRow> Campaigns { get; } = new();

    /// <summary>Rows returned by <see cref="GetDashboardSource"/>.</summary>
    public List<DashboardSourceRow> Dashboard { get; } = new();

    public IReadOnlyList<TierReportRow> GetTierReport()
    {
        return Tiers;
    }

    public IReadOnlyList<CampaignReportRow> GetCampaignReport()
    {
        return Campaigns;
    }

    public IReadOnlyList<DashboardSourceRow> GetDashboardSource()
    {
        return Dashboard;
    }
}
