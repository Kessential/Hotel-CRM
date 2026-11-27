using HotelCRM.Business.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Tests.Customers;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Loyalty;

/// <summary>
/// LoyaltyService over hand-written fakes: TC2-06 (a redemption lowers the balance, not the tier) and the
/// service side of Q10 (a refused redemption writes nothing; a cancel gives points and stock back once).
/// </summary>
public class LoyaltyServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 10, 0, 0);

    private readonly FakeRewardRepository _rewards = new();
    private readonly FakeRedemptionRepository _redemptions = new();
    private readonly FakeCustomerRepository _customers = new();
    private readonly FakePointLedger _ledger = new();
    private readonly LoyaltyService _service;
    private readonly Customer _customer;

    public LoyaltyServiceTests()
    {
        _service = new LoyaltyService(_rewards, _redemptions, _customers, _ledger);

        // TC2-06 data: a Gold customer with 5.100 lifetime points and the same balance.
        _customer = CustomerTestData.NewCustomer();
        _customer.EarnPoints(5100);
        _customers.Items.Add(_customer);
        _ledger.Add(PointTransaction.ForStay(_ledger.NextId(), _customer.Id, 5100, 99, Now.AddDays(-30)));
    }

    private Reward AddReward(int cost, MembershipTier minTier, int quantity = 5)
    {
        Reward reward = new(_rewards.Items.Count + 1, $"Quà {cost} điểm", cost, minTier, quantity, true);
        _rewards.Items.Add(reward);
        return reward;
    }

    [Fact]
    public void Redeem_Gold5100Gift600_BalanceDropsTo4500TierAndLifetimeStay()
    {
        Reward gift = AddReward(600, new StandardTier());

        RewardRedemption redemption = _service.Redeem(_customer.Id, gift.Id, 1, Now);

        Assert.Equal(4500, _service.GetBalance(_customer.Id));
        Assert.Equal((5100, GoldTier.TierName), (_customer.LifetimePoints, _customer.Tier.Name));
        Assert.Equal((600, 4), (redemption.PointsSpent, gift.Quantity));
        Assert.Equal(-600, _ledger.Lines.Last().Points);
    }

    [Fact]
    public void Redeem_GiftForVipOnly_ThrowsAndWritesNothing()
    {
        Reward gift = AddReward(1000, new VipTier());

        Assert.Throws<BusinessRuleException>(() => _service.Redeem(_customer.Id, gift.Id, 1, Now));

        Assert.Equal(5100, _service.GetBalance(_customer.Id));
        Assert.Equal(5, gift.Quantity);
        Assert.Empty(_redemptions.Items);
    }

    [Fact]
    public void CancelRedemption_Completed_GivesPointsAndUnitBack()
    {
        Reward gift = AddReward(600, new StandardTier());
        RewardRedemption redemption = _service.Redeem(_customer.Id, gift.Id, 1, Now);

        _service.CancelRedemption(redemption.Id, Now.AddHours(1));

        Assert.Equal(5100, _service.GetBalance(_customer.Id));
        Assert.Equal((RedemptionStatus.Cancelled, 5), (redemption.Status, gift.Quantity));
        PointTransaction refund = _ledger.Lines.Last();
        Assert.Equal((600, (int?)redemption.Id), (refund.Points, refund.RedemptionId));
    }

    [Fact]
    public void CancelRedemption_AlreadyCancelled_ThrowsAndGivesNothingTwice()
    {
        Reward gift = AddReward(600, new StandardTier());
        RewardRedemption redemption = _service.Redeem(_customer.Id, gift.Id, 1, Now);
        _service.CancelRedemption(redemption.Id, Now.AddHours(1));

        Assert.Throws<BusinessRuleException>(() => _service.CancelRedemption(redemption.Id, Now.AddHours(2)));

        Assert.Equal(5100, _service.GetBalance(_customer.Id));
        Assert.Equal(5, gift.Quantity);
    }
}
