namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// Boundary interface: the customer care figures the 360 dashboard (TV2) needs from the ticket and survey
/// subsystem (TV1). Declared by TV2, implemented by TV1 (<c>CustomerCareStats</c>); tests use
/// <c>FakeCustomerCareStats</c>. Signature agreed 29/11 (07-thiet-ke-lop.md, section 6.3).
/// Both methods take the whole list and answer in one query, so the dashboard makes no N+1 calls.
/// </summary>
public interface ICustomerCareStats
{
    /// <summary>
    /// L6: number of tickets and of complaint tickets per customer, for the given customers only.
    /// Customers without any ticket are left out; the caller reads them as 0.
    /// </summary>
    IReadOnlyDictionary<int, TicketCounts> GetTicketCounts(IReadOnlyCollection<int> customerIds);

    /// <summary>
    /// L6: average score (1-5) of each completed survey, for the given bookings only.
    /// Bookings without a completed survey are left out. Asked per booking, not per customer, because
    /// <c>surveys</c> only holds <c>BookingId</c> and TV1 may not join TV2's <c>bookings</c> table;
    /// the caller groups the bookings of each customer itself.
    /// </summary>
    IReadOnlyDictionary<int, decimal> GetSurveyAverages(IReadOnlyCollection<int> bookingIds);
}
