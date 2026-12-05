using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC11, F8.2.3: the 360 dashboard of the customers (R5, frm207). Joins the stays and spending of this subsystem with
/// the ticket and survey figures of the other one, which it sees only through <see cref="ICustomerCareStats"/> (L6).
/// Only reads.
/// </summary>
public sealed class DashboardService
{
    private readonly ICustomerReportQuery _customerReports;
    private readonly ICustomerCareStats _careStats;

    /// <summary>Creates the service on the request's report query and customer care figures.</summary>
    public DashboardService(ICustomerReportQuery customerReports, ICustomerCareStats careStats)
    {
        _customerReports = customerReports;
        _careStats = careStats;
    }

    /// <summary>
    /// R5, one row per customer who matches the filter, and the total line:
    /// 1. <c>actor.EnsureCanViewReports()</c>;
    /// 2. reads stays and spending of the matching customers, and their checked-out bookings;
    /// 3. asks the ticket subsystem once for the ticket counts of all of them, and once for the survey averages of all
    ///    those bookings (L6);
    /// 4. gives each customer the mean of the surveys of their own bookings;
    /// 5. sums the total line; its satisfaction is the mean over every survey (<c>10-kiem-thu.md</c> 5.1).
    /// </summary>
    /// <param name="actor">The logged-in employee.</param>
    /// <param name="keyword">Part of a name, phone or email; null or blank for any.</param>
    /// <param name="tierName">One tier name, or null for every tier.</param>
    /// <exception cref="AuthorizationException">The actor may not view reports.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public CustomerDashboard GetDashboard(Employee actor, string? keyword, string? tierName)
    {
        actor.EnsureCanViewReports();

        IReadOnlyList<CustomerSpendingRow> customers = _customerReports.GetCustomerSpending(keyword, tierName);
        HashSet<int> customerIds = customers.Select(c => c.CustomerId).ToHashSet();
        List<CheckedOutBookingRow> bookings = _customerReports.GetCheckedOutBookings()
            .Where(b => customerIds.Contains(b.CustomerId))
            .ToList();

        IReadOnlyDictionary<int, TicketCounts> tickets = _careStats.GetTicketCounts(customerIds);
        IReadOnlyDictionary<int, decimal> surveys =
            _careStats.GetSurveyAverages(bookings.Select(b => b.BookingId).ToList());
        ILookup<int, decimal> scores = bookings
            .Where(b => surveys.ContainsKey(b.BookingId))
            .ToLookup(b => b.CustomerId, b => surveys[b.BookingId]);

        List<DashboardRow> rows = customers
            .Select(c =>
            {
                TicketCounts counts = tickets.GetValueOrDefault(c.CustomerId) ?? new TicketCounts(0, 0);
                return new DashboardRow(
                    c.CustomerId, c.FullName, c.TierName, c.StayCount, c.TotalSpent,
                    counts.Total, counts.Complaints, Mean(scores[c.CustomerId]));
            })
            .ToList();

        return new CustomerDashboard(
            rows,
            rows.Sum(r => r.StayCount),
            rows.Sum(r => r.TotalSpent),
            rows.Sum(r => r.TicketCount),
            rows.Sum(r => r.ComplaintCount),
            Mean(surveys.Values));
    }

    // Average() of an empty sequence of decimal? is null, so "no survey" stays empty instead of 0.
    private static decimal? Mean(IEnumerable<decimal> scores)
    {
        return scores.Select(score => (decimal?)score).Average();
    }
}
