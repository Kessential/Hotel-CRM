using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Loyalty;

/// <summary><see cref="Reward.FindRedeemBlock"/>, the answer behind the "Đổi được?" column of frm205 (Q10).</summary>
public class RewardRedeemBlockTests
{
    // The reward of every case: 1500 points, Silver and above.
    [Theory]
    [InlineData(true, 2, "Silver", 1500, null)]
    [InlineData(true, 2, "VIP", 9000, null)]
    [InlineData(false, 2, "VIP", 9000, RedemptionBlock.Inactive)]
    [InlineData(true, 0, "VIP", 9000, RedemptionBlock.OutOfStock)]
    [InlineData(true, 2, "Standard", 9000, RedemptionBlock.TierTooLow)]
    [InlineData(true, 2, "Silver", 1499, RedemptionBlock.NotEnoughPoints)]
    [InlineData(false, 0, "Standard", 0, RedemptionBlock.Inactive)]
    public void FindRedeemBlock_ReturnsTheFirstReason(
        bool isActive, int quantity, string tierName, int balance, RedemptionBlock? expected)
    {
        var reward = new Reward(1, "Bữa tối cho hai người", 1500, new SilverTier(), quantity, isActive);

        Assert.Equal(expected, reward.FindRedeemBlock(MembershipTier.FromName(tierName), balance));
    }
}
