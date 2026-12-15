using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC11, F8.2.1 and F8.2.2: the reports on customers by tier (R3) and on the effect of the care campaigns (R4),
/// both on frm207. Only reads; the figures are summed by the queries behind the two interfaces.
/// </summary>
public sealed class CustomerReportService
{
    private readonly ICustomerReportQuery _customerReports;
    private readonly ICampaignRepository _campaigns;

    /// <summary>Creates the service on the request's queries.</summary>
    public CustomerReportService(ICustomerReportQuery customerReports, ICampaignRepository campaigns)
    {
        _customerReports = customerReports;
        _campaigns = campaigns;
    }

    /// <summary>
    /// R3, customers by tier:
    /// 1. <c>actor.EnsureCanViewReports()</c>;
    /// 2. reads one row per tier; the date range is on the check-out day (see <see cref="ICustomerReportQuery"/>).
    /// </summary>
    /// <param name="actor">The logged-in employee.</param>
    /// <param name="from">First day of the range, or null for no lower bound.</param>
    /// <param name="to">Last day of the range, included, or null for no upper bound.</param>
    /// <exception cref="AuthorizationException">The actor may not view reports.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<TierReportRow> GetTierReport(Employee actor, DateTime? from, DateTime? to)
    {
        actor.EnsureCanViewReports();

        return _customerReports.GetTierReport(from, to);
    }

    /// <summary>
    /// R4, effect of the care campaigns:
    /// 1. <c>actor.EnsureCanViewReports()</c>;
    /// 2. reads one row per campaign that starts in the range, with its counts by answer.
    /// </summary>
    /// <param name="actor">The logged-in employee.</param>
    /// <param name="from">First start day of the range, or null for no lower bound.</param>
    /// <param name="to">Last start day of the range, included, or null for no upper bound.</param>
    /// <exception cref="AuthorizationException">The actor may not view reports.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<CampaignReportRow> GetCampaignReport(Employee actor, DateTime? from, DateTime? to)
    {
        actor.EnsureCanViewReports();

        return _campaigns.GetReport(from, to);
    }
}
