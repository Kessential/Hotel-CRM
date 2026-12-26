using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Customers;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Loyalty;

/// <summary>TC2-06 and short checks of <see cref="LoyaltyService"/>, on fakes only.</summary>
public class LoyaltyServiceTests
{
    private const int CustomerId = 1;
    private const int RewardId = 5;
    private const int ReceptionistId = 3;

    private readonly FakeRewardRepository _rewards = new();
    private readonly FakeRewardRedemptionRepository _redemptions = new();
    private readonly FakePointTransactionRepository _points = new();
    private readonly FakeCustomerRepository _customers = new();

    // ---- TC2-06: redeeming spends the balance, never the lifetime points ----

    [Fact]
    [Trait("TC", "TC2-06")]
    public void Redeem_GoldCustomer_SpendsBalanceAndKeepsLifetimePointsAndTier()
    {
        // Arrange
        Customer customer = GoldCustomer();
        _customers.Put(customer);
        _rewards.Put(NewReward(pointsCost: 600, quantity: 3));
        _points.Balance = 5100;

        // Act
        RedeemResult result = NewService().Redeem(Receptionist(), CustomerId, RewardId, expectedCount: 0);

        // Assert
        Assert.Equal(4500, result.BalanceAfter);
        Assert.Equal(600, result.PointsSpent);
        Assert.Equal(5100, customer.LifetimePoints);
        Assert.IsType<GoldTier>(customer.Tier);
        Assert.Empty(_customers.Updated);
    }

    // ---- redemption (Q10) ----

    [Fact]
    public void Redeem_ValidRequest_WritesRedemptionLedgerLineAndStock()
    {
        _customers.Put(GoldCustomer());
        _rewards.Put(NewReward(pointsCost: 600, quantity: 3));
        _points.Balance = 5100;

        NewService().Redeem(Receptionist(), CustomerId, RewardId, expectedCount: 0);

        RewardRedemption redemption = _redemptions.FindById(1)!;
        Assert.Equal(ReceptionistId, redemption.ProcessedById);
        Assert.Equal(CustomerTestData.Now, redemption.RedeemedAt);
        PointTransaction line = Assert.Single(_points.Added);
        Assert.Equal(-600, line.Points);
        Assert.Equal(1, line.RedemptionId);
        Assert.Equal(2, _rewards.FindById(RewardId)!.Quantity);
        Assert.Equal([RewardId], _rewards.Updated);
    }

    [Fact]
    public void Redeem_BalanceOnePointShort_ThrowsBusinessRuleAndWritesNothing()
    {
        _customers.Put(GoldCustomer());
        _rewards.Put(NewReward(pointsCost: 600, quantity: 3));
        _points.Balance = 599;

        Assert.Throws<BusinessRuleException>(() => NewService().Redeem(Receptionist(), CustomerId, RewardId, expectedCount: 0));

        Assert.Equal(0, _redemptions.Count);
        Assert.Empty(_points.Added);
        Assert.Empty(_rewards.Updated);
    }

    [Fact]
    public void Redeem_ByAgent_ThrowsAuthorizationAndWritesNothing()
    {
        _customers.Put(GoldCustomer());
        _rewards.Put(NewReward(pointsCost: 600, quantity: 3));
        _points.Balance = 5100;

        Assert.Throws<AuthorizationException>(() => NewService().Redeem(Agent(), CustomerId, RewardId, expectedCount: 0));

        Assert.Equal(0, _redemptions.Count);
        Assert.Empty(_points.Added);
    }

    [Fact]
    public void CancelRedemption_CompletedOne_RefundsPointsAndReturnsStock()
    {
        _customers.Put(GoldCustomer());
        _rewards.Put(NewReward(pointsCost: 600, quantity: 3));
        _points.Balance = 5100;
        NewService().Redeem(Receptionist(), CustomerId, RewardId, expectedCount: 0);

        NewService().CancelRedemption(Receptionist(), 1);

        Assert.Equal(RedemptionStatus.Cancelled, _redemptions.FindById(1)!.Status);
        Assert.Equal(600, _points.Added[^1].Points);
        Assert.Equal(5100, _points.Balance);
        Assert.Equal(3, _rewards.FindById(RewardId)!.Quantity);
    }

    [Fact]
    public void CancelRedemption_AlreadyCancelled_ThrowsBusinessRuleAndRefundsOnce()
    {
        _customers.Put(GoldCustomer());
        _rewards.Put(NewReward(pointsCost: 600, quantity: 3));
        _points.Balance = 5100;
        NewService().Redeem(Receptionist(), CustomerId, RewardId, expectedCount: 0);
        NewService().CancelRedemption(Receptionist(), 1);

        Assert.Throws<BusinessRuleException>(() => NewService().CancelRedemption(Receptionist(), 1));

        Assert.Equal(2, _points.Added.Count);
        Assert.Equal(3, _rewards.FindById(RewardId)!.Quantity);
    }

    // ---- reward catalogue (F7.1) ----

    [Fact]
    public void SaveReward_NameOfAnotherRewardInOtherCase_ThrowsBusinessRuleAndAddsNothing()
    {
        _rewards.Put(NewReward(pointsCost: 600, quantity: 3));

        var error = Assert.Throws<BusinessRuleException>(
            () => NewService().SaveReward(Admin(), null, "VOUCHER SPA", 900, new StandardTier(), 1, true));

        Assert.Equal("Tên quà VOUCHER SPA đã được dùng.", error.Message);
        Assert.Empty(_rewards.Added);
    }

    [Fact]
    public void SaveReward_ExistingRewardKeepingItsName_SavesNewCost()
    {
        _rewards.Put(NewReward(pointsCost: 600, quantity: 3));

        NewService().SaveReward(Admin(), RewardId, "Voucher spa", 900, new SilverTier(), 10, false, originalQuantity: 3);

        Reward saved = _rewards.FindById(RewardId)!;
        Assert.Equal(900, saved.PointsCost);
        Assert.Equal(10, saved.Quantity);
        Assert.False(saved.IsActive);
    }

    [Fact]
    public void SaveReward_ByReceptionist_ThrowsAuthorizationAndAddsNothing()
    {
        Assert.Throws<AuthorizationException>(
            () => NewService().SaveReward(Receptionist(), null, "Quà mới", 100, new StandardTier(), 1, true));

        Assert.Empty(_rewards.Added);
    }

    private LoyaltyService NewService()
    {
        return new LoyaltyService(
            _rewards, _redemptions, _points, _customers, new FakeUnitOfWork(), new FixedClock(CustomerTestData.Now));
    }

    private static Customer GoldCustomer()
    {
        Customer customer = CustomerTestData.NewCustomer(CustomerId);
        customer.EarnPoints(5100);
        return customer;
    }

    private static Reward NewReward(int pointsCost, int quantity)
    {
        return new Reward(RewardId, "Voucher spa", pointsCost, new StandardTier(), quantity, isActive: true);
    }

    private static Employee Admin()
    {
        return new Administrator(
            1, "Lê Quản Trị", "0901000001", "admin@hotel.example", "admin", "hash", "salt", Office());
    }

    private static Employee Receptionist()
    {
        return new Receptionist(
            ReceptionistId, "Phạm Thu Lan", "0901000003", "lan@hotel.example", "letan", "hash", "salt", Office());
    }

    private static Employee Agent()
    {
        return new Agent(4, "Nguyễn Văn Bình", "0901000004", "binh@hotel.example", "binh", "hash", "salt", Office());
    }

    private static Department Office()
    {
        return new Department(1, "GUEST", "Quan hệ khách hàng");
    }
}
