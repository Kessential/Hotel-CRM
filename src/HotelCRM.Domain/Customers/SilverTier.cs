namespace HotelCRM.Domain.Customers;

/// <summary>Second tier, reached at 1000 points. Tickets are handled 10% faster.</summary>
public sealed class SilverTier : MembershipTier
{
    /// <summary>Value of <see cref="Name"/> for this tier.</summary>
    public const string TierName = "Silver";

    /// <inheritdoc />
    public override string Name => TierName;

    /// <inheritdoc />
    public override string DisplayName => "Bạc";

    /// <summary>0.9.</summary>
    public override double SlaFactor => 0.9;

    /// <summary>0.</summary>
    public override int PriorityBoost => 0;

    /// <summary>1.2.</summary>
    public override decimal EarnRate => 1.2m;

    /// <summary>1000.</summary>
    public override int MinPoints => 1000;

    /// <summary>Returns <see cref="GoldTier"/>.</summary>
    public override MembershipTier? Next()
    {
        return new GoldTier();
    }
}
