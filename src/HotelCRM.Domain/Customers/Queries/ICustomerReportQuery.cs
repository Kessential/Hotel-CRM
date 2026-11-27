namespace HotelCRM.Domain.Customers.Queries;

/// <summary>Report queries of frm207 (UC11, R3–R5) and of the customer block on the home page. Each method is one grouped JOIN query; cancelled bookings never count.</summary>
public interface ICustomerReportQuery
{
    /// <summary>R3: one row per tier that has customers.</summary>
    IReadOnlyList<TierReportRow> GetTierReport();

    /// <summary>R4: one row per campaign, newest start first.</summary>
    IReadOnlyList<CampaignReportRow> GetCampaignReport();

    /// <summary>R5: one row per customer, ordered by Id.</summary>
    IReadOnlyList<DashboardSourceRow> GetDashboardSource();

    /// <summary>Home page block: customer count and today's in-house, arrivals and departures.</summary>
    HomeStats GetHomeStats(DateTime today);

    /// <summary>
    /// Customers whose date of birth falls in one of <paramref name="months"/> (1-12); customers without a date
    /// of birth are left out. The service then keeps the exact days, so the database filters by month only.
    /// </summary>
    IReadOnlyList<BirthdaySourceRow> GetCustomersBornIn(IReadOnlyCollection<int> months);
}
