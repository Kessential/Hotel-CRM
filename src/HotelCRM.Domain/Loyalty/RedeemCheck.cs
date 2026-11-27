namespace HotelCRM.Domain.Loyalty;

/// <summary>Q10: answer of <see cref="Reward.CheckRedeem"/>: allowed, or the first reason it is not.</summary>
public enum RedeemCheck
{
    /// <summary>The customer may redeem the gift.</summary>
    Allowed,

    /// <summary>The gift is no longer offered.</summary>
    Inactive,

    /// <summary>No unit left in stock.</summary>
    OutOfStock,

    /// <summary>The customer's tier is below the gift's minimum tier.</summary>
    TierTooLow,

    /// <summary>The point balance is below the gift's cost.</summary>
    NotEnoughPoints,
}
