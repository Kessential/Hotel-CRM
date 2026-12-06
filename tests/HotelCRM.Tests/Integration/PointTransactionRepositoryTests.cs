using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="PointTransactionRepository"/>, and a whole redemption and its cancellation written through the
/// three loyalty repositories (Q10), on the seeded temporary database (P3, TV2); not one of the four integration cases
/// of PLAN 5.8. Expected values are read by hand from the point_transactions of seed.sql.
/// </summary>
public class PointTransactionRepositoryTests
{
    [Theory]
    [InlineData(1, 11020)] // 15,500 earned by stays and 20 goodwill points, 3,000 + 1,500 spent on rewards
    [InlineData(13, 5120)] // 5,100 by stays and 20 goodwill points; redemption 9 taken (-1,500) and given back (+1,500)
    [InlineData(29, 0)] // no ledger line at all
    public void GetBalance_Seed_SumOfEveryLine(int customerId, int expected)
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new PointTransactionRepository(unitOfWork);

        // Act
        int balance = repository.GetBalance(customerId);

        // Assert
        Assert.Equal(expected, balance);
    }

    [Fact]
    public void GetLedger_CustomerThirteen_NewestFirstWithRunningBalance()
    {
        // Arrange: in time order 70 +10, 18 +1,500, 78 +10, 29 +3,000, 53 +600, 54 -1,500, 55 +1,500
        // → balances 10, 1,510, 1,520, 4,520, 5,120, 3,620, 5,120.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new PointTransactionRepository(unitOfWork);

        // Act
        IReadOnlyList<PointLedgerRow> ledger = repository.GetLedger(13);

        // Assert
        Assert.Equal([55, 54, 53, 29, 78, 18, 70], ledger.Select(row => row.Id));
        Assert.Equal([5120, 3620, 5120, 4520, 1520, 1510, 10], ledger.Select(row => row.BalanceAfter));
        PointLedgerRow refund = ledger[0];
        Assert.Equal(PointReason.Redemption, refund.Reason);
        Assert.Equal(1500, refund.Points);
        Assert.Equal(9, refund.RedemptionId);
        Assert.Null(refund.BookingId);
        Assert.Equal(27, ledger[3].BookingId);
    }

    [Fact]
    public void Add_SecondStayLineForTheSameBooking_UniqueIndexStopsItAsDataAccessException()
    {
        // Arrange: booking 1 already earned its points (line 1). Q9: a stay earns points once.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new PointTransactionRepository(unitOfWork);
        PointTransaction again = PointTransaction.ForStay(0, 1, 2000, 1, new DateTime(2026, 12, 4, 9, 0, 0));

        // Act
        var exception = Assert.Throws<DataAccessException>(() => repository.Add(again));

        // Assert
        Assert.Equal("Không ghi được giao dịch điểm của khách hàng 1.", exception.Message);
        Assert.Equal(11020, repository.GetBalance(1));
    }

    [Fact]
    public void RedeemThenCancel_ThroughTheThreeRepositories_StockAndBalanceComeBack()
    {
        // Arrange: customer 12 (Standard, 920 points) takes reward 1 (Voucher spa, 800 points, Standard, 19 left).
        // The seed ends at redemption 12 and ledger line 95.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var customers = new CustomerRepository(unitOfWork);
        var rewards = new RewardRepository(unitOfWork);
        var redemptions = new RewardRedemptionRepository(unitOfWork);
        var ledger = new PointTransactionRepository(unitOfWork);
        DateTime redeemedAt = new(2026, 12, 4, 9, 0, 0);
        DateTime cancelledAt = new(2026, 12, 4, 9, 30, 0);

        // Act 1: redeem, in one transaction as LoyaltyService will.
        int redemptionId = unitOfWork.Execute(() =>
        {
            Reward reward = rewards.FindById(1)!;
            MembershipTier tier = customers.FindById(12)!.Tier;
            RewardRedemption redemption = reward.Redeem(0, 12, tier, ledger.GetBalance(12), 3, redeemedAt);
            int id = redemptions.Add(redemption);
            rewards.Update(reward);
            ledger.Add(PointTransaction.ForRedemption(0, redemptions.FindById(id)!));
            return id;
        });
        int stockAfterRedeem = rewards.FindById(1)!.Quantity;
        int balanceAfterRedeem = ledger.GetBalance(12);
        PointLedgerRow spentLine = ledger.GetLedger(12)[0];

        // Act 2: cancel it.
        unitOfWork.Execute(() =>
        {
            Reward reward = rewards.FindById(1)!;
            RewardRedemption redemption = redemptions.FindById(redemptionId)!;
            reward.CancelRedemption(redemption);
            redemptions.Update(redemption);
            rewards.Update(reward);
            ledger.Add(PointTransaction.ForRefund(0, redemption, cancelledAt));
        });

        // Assert
        Assert.Equal(13, redemptionId);
        Assert.Equal(18, stockAfterRedeem);
        Assert.Equal(120, balanceAfterRedeem);
        Assert.Equal(96, spentLine.Id);
        Assert.Equal(-800, spentLine.Points);
        Assert.Equal(120, spentLine.BalanceAfter);
        Assert.Equal(13, spentLine.RedemptionId);
        Assert.Equal(19, rewards.FindById(1)!.Quantity);
        Assert.Equal(920, ledger.GetBalance(12));
        Assert.Equal(RedemptionStatus.Cancelled, redemptions.FindById(redemptionId)!.Status);
        Assert.Equal(920, customers.FindById(12)!.LifetimePoints);
    }
}
