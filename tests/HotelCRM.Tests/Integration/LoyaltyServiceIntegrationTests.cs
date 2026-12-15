using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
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
        RedeemResult result = service.Redeem(Account(unitOfWork, ReceptionistId), 3, 3);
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
