using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of <see cref="LoyaltyService"/> (UC09) with the real repositories on the seeded temporary database
/// (P3, TV2); not one of the four integration cases of PLAN 5.8. Hand count from seed.sql: customer 3 (VIP) has
/// ledger lines +1500, +3600, +3750, +4500, +10 (goodwill), +2250 and -2000, so 13610; reward 3 "Bữa tối cho hai người" costs
/// 1500 with 14 left; reward 2 has 8 left and redemption 12 of customer 3 took one for 2000.
/// </summary>
public class LoyaltyServiceIntegrationTests
{
    // Seed account "letan".
    private const int ReceptionistId = 3;

    [Fact]
    public void Redeem_VipCustomer_StoresRedemptionLedgerLineAndStock()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        LoyaltyService service = NewService(unitOfWork);

        // Act
        RedeemResult result = service.Redeem(Account(unitOfWork, ReceptionistId), 3, 3, expectedCount: 1);
        LoyaltyAccount account = service.GetLedger(3);

        // Assert
        Assert.Equal(12110, result.BalanceAfter);
        Assert.Equal(12110, account.Balance);
        Assert.Equal(-1500, account.Ledger[0].Points);
        Assert.Equal(account.Redemptions[0].Id, account.Ledger[0].RedemptionId);
        Assert.Equal(13, new RewardRepository(unitOfWork).FindById(3)!.Quantity);
    }

    [Fact]
    public void CancelRedemption_SeededOne_StoresStatusRefundAndStock()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        LoyaltyService service = NewService(unitOfWork);

        // Act
        service.CancelRedemption(Account(unitOfWork, ReceptionistId), 12);
        LoyaltyAccount account = service.GetLedger(3);

        // Assert
        Assert.Equal(15610, account.Balance);
        Assert.Equal(2000, account.Ledger[0].Points);
        Assert.Equal(12, account.Ledger[0].RedemptionId);
        Assert.Equal(RedemptionStatus.Cancelled, new RewardRedemptionRepository(unitOfWork).FindById(12)!.Status);
        Assert.Equal(9, new RewardRepository(unitOfWork).FindById(2)!.Quantity);
    }

    [Fact]
    public void Redeem_StaleTabRejected_FreshTabCanRedeemSameGift()
    {
        using var db = new TestDatabase();
        using UnitOfWork first = db.CreateUnitOfWork();
        using UnitOfWork second = db.CreateUnitOfWork();
        var actor = Account(first, ReceptionistId);
        int count = NewService(second).GetLedger(3).Redemptions.Count;

        NewService(first).Redeem(actor, 3, 1, count);
        Assert.Throws<BusinessRuleException>(() => NewService(second).Redeem(actor, 3, 1, count));

        using UnitOfWork read = db.CreateUnitOfWork();
        LoyaltyAccount account = NewService(read).GetLedger(3);
        Assert.Equal(12810, account.Balance);
        Assert.Equal(count + 1, account.Redemptions.Count);
        Assert.Equal(18, new RewardRepository(read).FindById(1)!.Quantity);
        Assert.Equal(12010, NewService(second).Redeem(actor, 3, 1, account.Redemptions.Count).BalanceAfter);
        Assert.Equal(count + 2, NewService(read).GetLedger(3).Redemptions.Count);
        Assert.Equal(17, new RewardRepository(read).FindById(1)!.Quantity);
    }

    [Fact]
    public void SaveReward_StockChanged_RejectsOldEditAndAllowsFreshEditAndInsert()
    {
        using var db = new TestDatabase();
        using UnitOfWork editor = db.CreateUnitOfWork();
        using UnitOfWork desk = db.CreateUnitOfWork();
        Employee admin = Account(editor, 1);
        var service = NewService(editor);
        int original = new RewardRepository(editor).FindById(1)!.Quantity;
        NewService(desk).Redeem(Account(desk, ReceptionistId), 3, 1, expectedCount: 1);

        Assert.Throws<BusinessRuleException>(() =>
            service.SaveReward(admin, 1, "Changed", 900, new StandardTier(), original, true, original));

        using UnitOfWork read = db.CreateUnitOfWork();
        var rewards = new RewardRepository(read);
        Reward current = rewards.FindById(1)!;
        Assert.Equal(18, current.Quantity);
        Assert.Equal("Voucher spa", current.Name);
        Assert.Equal(800, current.PointsCost);
        service.SaveReward(admin, 1, "Changed", 900, new StandardTier(), 25, true, current.Quantity);
        Assert.Equal(25, rewards.FindById(1)!.Quantity);
        int id = service.SaveReward(admin, null, "New gift", 100, new StandardTier(), 2, true);
        Assert.Equal(2, rewards.FindById(id)!.Quantity);
    }

    [Theory]
    [InlineData(int.MaxValue, false)]
    [InlineData(int.MaxValue - 1, true)]
    public void CancelRedemption_StockLimit_RefundsOnlyWhenStockFits(int quantity, bool canReturn)
    {
        using var database = new TestDatabase();
        using UnitOfWork writer = database.CreateUnitOfWork();
        var service = NewService(writer);
        var reward = new RewardRepository(writer).FindById(2)!;
        service.SaveReward(Account(writer, 1), 2, reward.Name, reward.PointsCost,
            new StandardTier(), quantity, true, reward.Quantity);
        int before = service.GetLedger(3).Ledger.Count;
        var actor = Account(writer, ReceptionistId);

        if (canReturn)
        {
            service.CancelRedemption(actor, 12);
        }
        else
        {
            Assert.Throws<BusinessRuleException>(() => service.CancelRedemption(actor, 12));
        }

        using UnitOfWork reader = database.CreateUnitOfWork();
        var account = NewService(reader).GetLedger(3);
        Assert.Equal(canReturn ? 15610 : 13610, account.Balance);
        Assert.Equal(before + (canReturn ? 1 : 0), account.Ledger.Count);
        Assert.Equal(int.MaxValue, new RewardRepository(reader).FindById(2)!.Quantity);
        Assert.Equal(canReturn ? RedemptionStatus.Cancelled : RedemptionStatus.Completed,
            new RewardRedemptionRepository(reader).FindById(12)!.Status);
    }

    private static LoyaltyService NewService(UnitOfWork unitOfWork)
    {
        return new LoyaltyService(
            new RewardRepository(unitOfWork),
            new RewardRedemptionRepository(unitOfWork),
            new PointTransactionRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            unitOfWork,
            new FixedClock(new DateTime(2026, 12, 5, 9, 0, 0)));
    }

    private static Employee Account(UnitOfWork unitOfWork, int employeeId)
    {
        return new EmployeeRepository(unitOfWork).FindById(employeeId)!;
    }
}
