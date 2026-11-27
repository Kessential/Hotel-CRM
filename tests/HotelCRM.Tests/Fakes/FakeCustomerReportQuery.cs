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

    /// <summary>Customers with a date of birth; <see cref="GetCustomersBornIn"/> filters them by month like the SQL query.</summary>
    public List<BirthdaySourceRow> Birthdays { get; } = new();

    /// <summary>Months asked by the last call of <see cref="GetCustomersBornIn"/>.</summary>
    public IReadOnlyCollection<int> AskedMonths { get; private set; } = [];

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

    public HomeStats GetHomeStats(DateTime today)
    {
        return new HomeStats(0, 0, 0, 0);
    }

    public IReadOnlyList<BirthdaySourceRow> GetCustomersBornIn(IReadOnlyCollection<int> months)
    {
        AskedMonths = months;
        return Birthdays.Where(b => months.Contains(b.DateOfBirth.Month)).ToList();
    }
}
