namespace HotelCRM.Domain.Customers.Queries;

/// <summary>
/// R5: what TV2's own tables give for one customer. The ticket and survey figures come from TV1 through
/// <c>ICustomerCareStats</c>, so the checked-out booking Ids are kept to ask for their survey scores.
/// </summary>
/// <param name="StayCount">Checked-out stays.</param>
/// <param name="TotalSpent">Sum of checked-out stays in VND.</param>
/// <param name="CheckedOutBookingIds">Bookings whose surveys count for the satisfaction average.</param>
public sealed record DashboardSourceRow(
    int CustomerId,
    string FullName,
    string TierName,
    int StayCount,
    decimal TotalSpent,
    IReadOnlyList<int> CheckedOutBookingIds);
