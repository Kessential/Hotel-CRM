namespace HotelCRM.Domain.Loyalty;

/// <summary>One row of the "Lượt đổi" tab of frm205; each column is a field of BM6.</summary>
/// <param name="Id">Redemption Id, shown as "Mã".</param>
/// <param name="RedeemedAt">When the reward was handed over.</param>
/// <param name="RewardId">Reward handed over.</param>
/// <param name="RewardName">Name of the reward.</param>
/// <param name="PointsSpent">Points fixed at the time of the redemption, not the reward's current cost.</param>
/// <param name="Status">Completed or Cancelled; the page shows its Vietnamese name and locks "Hủy" by it.</param>
public sealed record RedemptionRow(
    int Id,
    DateTime RedeemedAt,
    int RewardId,
    string RewardName,
    int PointsSpent,
    RedemptionStatus Status);
