namespace HotelCRM.Domain.Customers;

/// <summary>
/// The part of one row of report R5 (customer 360 dashboard, frm207) that comes from TV2's tables. The dashboard
/// service adds the ticket counts and the satisfaction score through <c>ICustomerCareStats</c> (L6).
/// </summary>
/// <param name="CustomerId">The customer.</param>
/// <param name="FullName">Full name.</param>
/// <param name="TierName">Stored tier.</param>
/// <param name="StayCount">Checked-out bookings; reserved, in-progress and cancelled ones do not count.</param>
/// <param name="TotalSpent">Nights x price fixed at booking of those bookings, in VND; 0 when there is none.</param>
public sealed record CustomerSpendingRow(
    int CustomerId,
    string FullName,
    string TierName,
    int StayCount,
    decimal TotalSpent);
