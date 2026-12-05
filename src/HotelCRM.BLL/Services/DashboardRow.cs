namespace HotelCRM.BLL.Services;

/// <summary>One customer on the 360 dashboard (R5, frm207).</summary>
/// <param name="CustomerId">The customer.</param>
/// <param name="FullName">Full name.</param>
/// <param name="TierName">Stored tier.</param>
/// <param name="StayCount">Checked-out bookings.</param>
/// <param name="TotalSpent">Nights x price fixed at booking of those bookings, in VND.</param>
/// <param name="TicketCount">Tickets of the customer, in any state.</param>
/// <param name="ComplaintCount">How many of them are complaints.</param>
/// <param name="Satisfaction">
/// Mean of the average scores of the customer's completed surveys, 1 to 5, not rounded; null when there is none.
/// </param>
public sealed record DashboardRow(
    int CustomerId,
    string FullName,
    string TierName,
    int StayCount,
    decimal TotalSpent,
    int TicketCount,
    int ComplaintCount,
    decimal? Satisfaction);
