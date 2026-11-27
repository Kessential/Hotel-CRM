using HotelCRM.Business.Reporting;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Business.Services;

/// <summary>
/// Use case UC11, report R5 "Dashboard 360" (frm207, L6): TV2's stays and spending joined with TV1's ticket
/// and survey figures. TV1's data comes only through <see cref="ICustomerCareStats"/>, in two batch calls.
/// Also feeds the customer block of the home page (frm001): today's figures and the coming birthdays.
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

    /// <summary>Customer count and today's in-house guests, arrivals and departures (home page).</summary>
    public HomeStats GetHomeStats(DateTime today)
    {
        return _query.GetHomeStats(today);
    }

    /// <summary>
    /// Customers whose birthday is within <paramref name="days"/> days from <paramref name="today"/>, today included.
    /// Steps: 1. list the months the window touches (two at most for a 30-day window, e.g. December and January);
    /// 2. read the customers born in those months; 3. for each, find the next birthday on or after today
    /// (someone born on 29/02 celebrates on 28/02 in a non-leap year); 4. keep those within the window, soonest first.
    /// </summary>
    public IReadOnlyList<UpcomingBirthday> GetUpcomingBirthdays(DateTime today, int days)
    {
        DateTime from = today.Date;
        DateTime to = from.AddDays(days);
        List<int> months = new();
        for (DateTime d = new(from.Year, from.Month, 1); d <= to; d = d.AddMonths(1))
        {
            months.Add(d.Month);
        }

        return _query.GetCustomersBornIn(months)
            .Select(c => (Customer: c, Next: NextBirthday(c.DateOfBirth, from)))
            .Where(x => x.Next <= to)
            .OrderBy(x => x.Next)
            .Select(x => new UpcomingBirthday(x.Customer.CustomerId, x.Customer.FullName, x.Customer.TierName,
                x.Customer.Phone, x.Customer.Email, x.Next, (x.Next - from).Days, x.Next.Year - x.Customer.DateOfBirth.Year))
            .ToList();
    }

    /// <summary>First birthday on or after <paramref name="today"/>.</summary>
    private static DateTime NextBirthday(DateTime dateOfBirth, DateTime today)
    {
        DateTime thisYear = BirthdayIn(today.Year, dateOfBirth);
        return thisYear >= today ? thisYear : BirthdayIn(today.Year + 1, dateOfBirth);
    }

    /// <summary>The birthday in <paramref name="year"/>; 29/02 becomes 28/02 when the year is not a leap year.</summary>
    private static DateTime BirthdayIn(int year, DateTime dateOfBirth)
    {
        int day = Math.Min(dateOfBirth.Day, DateTime.DaysInMonth(year, dateOfBirth.Month));
        return new DateTime(year, dateOfBirth.Month, day);
    }
}
