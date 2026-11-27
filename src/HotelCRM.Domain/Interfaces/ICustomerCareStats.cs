namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// Boundary interface (L6): customer care figures for the 360 dashboard. Declared by TV2, implemented by TV1
/// (<c>CustomerCareStats</c>); tests use <c>FakeCustomerCareStats</c>. Signature as agreed in
/// <c>07-thiet-ke-lop.md</c>: both methods take a batch of Ids so the dashboard makes one call, not one per row.
/// </summary>
public interface ICustomerCareStats
{
    /// <summary>L6: number of tickets and of complaint tickets per customer, for the given customers only.</summary>
    IReadOnlyDictionary<int, TicketCounts> GetTicketCounts(IReadOnlyCollection<int> customerIds);

    /// <summary>
    /// L6: average score (1-5) of each completed survey, for the given bookings only.
    /// Bookings without a completed survey are left out.
    /// </summary>
    IReadOnlyDictionary<int, decimal> GetSurveyAverages(IReadOnlyCollection<int> bookingIds);
}
