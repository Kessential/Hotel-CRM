namespace HotelCRM.Domain.Customers.Queries;

/// <summary>Report queries of frm207 (UC11, R3–R5). Each method is one grouped JOIN query; cancelled bookings never count.</summary>
public interface ICustomerReportQuery
{
    /// <summary>R3: one row per tier that has customers.</summary>
    IReadOnlyList<TierReportRow> GetTierReport();

    /// <summary>R4: one row per campaign, newest start first.</summary>
    IReadOnlyList<CampaignReportRow> GetCampaignReport();

    /// <summary>R5: one row per customer, ordered by Id.</summary>
    IReadOnlyList<DashboardSourceRow> GetDashboardSource();
}
