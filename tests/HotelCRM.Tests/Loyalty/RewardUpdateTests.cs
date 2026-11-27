using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Loyalty;

/// <summary>Editing a gift of the catalogue (frm204): all-or-nothing checks, and old redemptions keep their points.</summary>
public class RewardUpdateTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 10, 0, 0);

    [Fact]
    public void Update_InvalidCost_ThrowsAndKeepsEveryOldValue()
    {
        Reward reward = new(1, "Voucher spa", 1500, new SilverTier(), 15, true);

        Assert.Throws<ValidationException>(() => reward.Update("Voucher spa 90 phút", 0, new GoldTier(), 10, false));

        Assert.Equal(("Voucher spa", 1500, SilverTier.TierName, 15, true),
            (reward.Name, reward.PointsCost, reward.MinTier.Name, reward.Quantity, reward.IsActive));
    }

    [Fact]
    public void Update_NewCost_PastRedemptionKeepsFixedPoints()
    {
        Reward reward = new(1, "Voucher spa", 1500, new SilverTier(), 15, true);
        RewardRedemption past = reward.Redeem(7, 2, new GoldTier(), 4000, 1, Now);

        reward.Update("Voucher spa", 2000, new SilverTier(), 14, true);

        Assert.Equal(1500, past.PointsSpent);
        Assert.Equal(2000, reward.PointsCost);
    }
}
