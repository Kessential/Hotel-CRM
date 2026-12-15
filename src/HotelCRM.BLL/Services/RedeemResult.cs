namespace HotelCRM.BLL.Services;

/// <summary>Outcome of <see cref="LoyaltyService.Redeem"/>, for the message on frm205.</summary>
/// <param name="RewardName">Reward handed over.</param>
/// <param name="PointsSpent">Points fixed in the redemption (Q10).</param>
/// <param name="BalanceAfter">Balance of the customer after the redemption.</param>
public sealed record RedeemResult(string RewardName, int PointsSpent, int BalanceAfter);
