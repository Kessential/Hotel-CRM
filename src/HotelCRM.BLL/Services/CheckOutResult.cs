namespace HotelCRM.BLL.Services;

/// <summary>What a check-out gave the guest, so frm203 can tell the user (UC08 step C3).</summary>
/// <param name="Points">Points of the stay (Q9); 0 when the amount is too small to earn any.</param>
/// <param name="TierName">The customer's tier after the check-out.</param>
/// <param name="Upgraded">Whether this check-out moved the customer to a higher tier.</param>
public sealed record CheckOutResult(int Points, string TierName, bool Upgraded);
