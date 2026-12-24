namespace HotelCRM.Domain.Customers;

/// <summary>
/// One row of report R3 (customers by tier, frm207). Every tier has a row, even with no customer.
/// </summary>
/// <param name="TierName">One <see cref="MembershipTier.Name"/>.</param>
/// <param name="CustomerCount">Customers whose stored tier is this one now; not limited by the date range.</param>
/// <param name="TotalSpent">
/// Nights x price fixed at booking of the checked-out bookings whose check-out day is in the range, in VND.
/// </param>
/// <param name="PointsEarned">Stay and goodwill points written in the range.</param>
/// <param name="PointsRedeemed">
/// Points spent by the redemptions made in the range that are not cancelled; never negative. Cancelling a
/// redemption later lowers the figure of the range in which it was made.
/// </param>
public sealed record TierReportRow(
    string TierName,
    int CustomerCount,
    decimal TotalSpent,
    long PointsEarned,
    long PointsRedeemed);
