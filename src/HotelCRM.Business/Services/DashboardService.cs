using HotelCRM.Business.Reporting;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Business.Services;

/// <summary>
/// Use case UC11, report R5 "Dashboard 360" (frm207, L6): TV2's stays and spending joined with TV1's ticket
/// and survey figures. TV1's data comes only through <see cref="ICustomerCareStats"/>, in two batch calls.
/// </summary>
public sealed class DashboardService
{
    private readonly ICustomerReportQuery _query;
    private readonly ICustomerCareStats _care;

    /// <summary>Creates the service over TV2's report query and TV1's boundary interface.</summary>
    public DashboardService(ICustomerReportQuery query, ICustomerCareStats care)
    {
        _query = query;
        _care = care;
    }

    /// <summary>
    /// R5. Steps: 1. read stays and spending per customer; 2. ask TV1 for the ticket counts of all customers
    /// in one call; 3. ask TV1 for the survey averages of all checked-out bookings in one call;
    /// 4. per customer, average the survey averages of their bookings (empty when none);
    /// 5. total line: sums, and the satisfaction mean over every survey (not over the rows).
    /// </summary>
    public Dashboard360 GetDashboard()
    {
        IReadOnlyList<DashboardSourceRow> source = _query.GetDashboardSource();
        IReadOnlyDictionary<int, TicketCounts> tickets = _care.GetTicketCounts(source.Select(s => s.CustomerId).ToList());
        IReadOnlyDictionary<int, decimal> surveys = _care.GetSurveyAverages(source.SelectMany(s => s.CheckedOutBookingIds).ToList());

        List<Customer360Row> rows = new();
        foreach (DashboardSourceRow s in source)
        {
            TicketCounts counts = tickets.GetValueOrDefault(s.CustomerId) ?? new TicketCounts(0, 0);
            List<decimal> scores = s.CheckedOutBookingIds.Where(surveys.ContainsKey).Select(id => surveys[id]).ToList();
            rows.Add(new Customer360Row(s.CustomerId, s.FullName, s.TierName, s.StayCount, s.TotalSpent,
                counts.Total, counts.Complaints, scores.Count == 0 ? null : scores.Average()));
        }

        return new Dashboard360(
            rows,
            rows.Sum(r => r.StayCount),
            rows.Sum(r => r.TotalSpent),
            rows.Sum(r => r.TicketCount),
            rows.Sum(r => r.ComplaintCount),
            surveys.Count == 0 ? null : surveys.Values.Average());
    }
}
