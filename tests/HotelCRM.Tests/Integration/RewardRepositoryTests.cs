using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="RewardRepository"/> and <see cref="RewardRedemptionRepository"/> on the seeded temporary
/// database (P3, TV2); not one of the four integration cases of PLAN 5.8. Seed: 7 rewards, 12 redemptions
/// (9 and 11 cancelled).
/// </summary>
public class RewardRepositoryTests
{
    [Fact]
    public void GetAll_Seed_SevenRewardsByCostInactiveOneIncluded()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RewardRepository(unitOfWork);

        // Act
        IReadOnlyList<Reward> rewards = repository.GetAll();

        // Assert: 300, 800, 1200, 1500, 2000, 3000, 6000 points.
        Assert.Equal([7, 1, 4, 3, 2, 5, 6], rewards.Select(reward => reward.Id));
        Reward laundry = rewards[0];
        Assert.Equal("Phiếu giặt ủi", laundry.Name);
        Assert.False(laundry.IsActive);
        Reward upgrade = rewards[5];
        Assert.Equal("Gold", upgrade.MinTier.Name);
        Assert.Equal(0, upgrade.Quantity);
    }

    [Fact]
    public void AddThenUpdate_NewReward_ReadBackAsSaved()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RewardRepository(unitOfWork);

        // Act
        int id = repository.Add(new Reward(0, "Bánh sinh nhật", 500, new SilverTier(), 10, true));
        repository.Update(new Reward(id, "Bánh sinh nhật nhỏ", 400, new GoldTier(), 5, false));
        Reward? saved = repository.FindById(id);

        // Assert
        Assert.Equal(8, id);
        Assert.NotNull(saved);
        Assert.Equal("Bánh sinh nhật nhỏ", saved.Name);
        Assert.Equal(400, saved.PointsCost);
        Assert.Equal("Gold", saved.MinTier.Name);
        Assert.Equal(5, saved.Quantity);
        Assert.False(saved.IsActive);
    }

    [Fact]
    public void Add_NameAlreadyUsed_UniqueColumnStopsItAsDataAccessException()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RewardRepository(unitOfWork);

        // Act
        var exception = Assert.Throws<DataAccessException>(
            () => repository.Add(new Reward(0, "Voucher spa", 900, new StandardTier(), 3, true)));

        // Assert
        Assert.Equal("Không lưu được quà \"Voucher spa\".", exception.Message);
    }

    [Fact]
    public void FindRedemption_CancelledInSeed_RestoredAsCancelledWithFixedPoints()
    {
        // Arrange: redemption 9, customer 13, reward 3, 1,500 points, cancelled.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RewardRedemptionRepository(unitOfWork);

        // Act
        RewardRedemption? redemption = repository.FindById(9);

        // Assert
        Assert.NotNull(redemption);
        Assert.Equal(RedemptionStatus.Cancelled, redemption.Status);
        Assert.Equal(13, redemption.CustomerId);
        Assert.Equal(3, redemption.RewardId);
        Assert.Equal(1500, redemption.PointsSpent);
        Assert.Equal(new DateTime(2026, 11, 10, 19, 0, 0), redemption.RedeemedAt);
    }

    [Fact]
    public void GetRedemptionsByCustomer_CustomerTwo_NewestFirstWithRewardNames()
    {
        // Arrange: customer 2 redeemed reward 5 on 20/09 and reward 6 on 12/11.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RewardRedemptionRepository(unitOfWork);

        // Act
        IReadOnlyList<RedemptionRow> rows = repository.GetByCustomer(2);

        // Assert
        Assert.Equal([10, 2], rows.Select(row => row.Id));
        Assert.Equal(["Gói nghỉ dưỡng cuối tuần", "Nâng hạng phòng lên Suite"], rows.Select(row => row.RewardName));
        Assert.Equal([6000, 3000], rows.Select(row => row.PointsSpent));
        Assert.All(rows, row => Assert.Equal(RedemptionStatus.Completed, row.Status));
    }
}
