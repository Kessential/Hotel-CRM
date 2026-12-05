namespace HotelCRM.Domain.Loyalty;

/// <summary>Q10: why a customer may not redeem a reward now. Found by <see cref="Reward.FindRedeemBlock"/>.</summary>
public enum RedemptionBlock
{
    /// <summary>The reward is no longer offered.</summary>
    Inactive,

    /// <summary>No unit is left.</summary>
    OutOfStock,

    /// <summary>The customer's tier is below the minimum tier of the reward.</summary>
    TierTooLow,

    /// <summary>The point balance is below the points cost.</summary>
    NotEnoughPoints,
}
