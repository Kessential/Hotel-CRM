using HotelCRM.BLL.Segments;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// TC2-14 (Q6): permissions are checked by the services, on the seeded temporary database. Seed accounts: admin (1),
/// letan (3), an (4, customer care). Hand count from seed.sql: customer 3 has 13610 points, reward 3 costs 1500 with
/// 14 left, there are 3 campaigns, and customers 1, 2 and 3 are the VIP customers, all with marketing consent.
/// Open complaints do not matter here, so the ticket subsystem is the fake with none.
/// </summary>
public class RbacIntegrationTests
{
    private const int AdminId = 1;
    private const int ReceptionistId = 3;
    private const int AgentId = 4;

    [Fact]
    [Trait("TC", "TC2-14")]
    public void Redeem_ByAgent_ThrowsAuthorizationAndLeavesDatabaseUnchanged()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        LoyaltyService service = NewLoyaltyService(unitOfWork);

        // Act
        Assert.Throws<AuthorizationException>(() => service.Redeem(Account(unitOfWork, AgentId), 3, 3, expectedCount: 1));

        // Assert
        Assert.Equal(13610, service.GetLedger(3).Balance);
        Assert.Equal(14, new RewardRepository(unitOfWork).FindById(3)!.Quantity);
    }

    [Fact]
    [Trait("TC", "TC2-14")]
    public void CreateCampaign_ByReceptionist_ThrowsAuthorizationAndLeavesDatabaseUnchanged()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        CampaignService service = NewCampaignService(unitOfWork);

        // Act
        Assert.Throws<AuthorizationException>(
            () => service.Create(Account(unitOfWork, ReceptionistId), Draft(), [1, 2, 3]));

        // Assert
        Assert.Equal(3, service.GetAll().Count);
    }

    [Fact]
    [Trait("TC", "TC2-14")]
    public void RedeemAndCreateCampaign_ByAdministrator_BothSucceed()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        Employee admin = Account(unitOfWork, AdminId);
        CampaignService campaigns = NewCampaignService(unitOfWork);

        // Act
        RedeemResult redeemed = NewLoyaltyService(unitOfWork).Redeem(admin, 3, 3, expectedCount: 1);
        CampaignCreated created = campaigns.Create(admin, Draft(), [1, 2, 3]);

        // Assert
        Assert.Equal(12110, redeemed.BalanceAfter);
        Assert.Equal(3, created.TargetCount);
        Assert.Equal(4, campaigns.GetAll().Count);
        Assert.Equal([1, 2, 3], campaigns.GetDetail(created.Id).Targets.Select(t => t.Target.CustomerId).Order());
    }

    private static LoyaltyService NewLoyaltyService(UnitOfWork unitOfWork)
    {
        return new LoyaltyService(
            new RewardRepository(unitOfWork),
            new RewardRedemptionRepository(unitOfWork),
            new PointTransactionRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            unitOfWork,
            Clock());
    }

    private static CampaignService NewCampaignService(UnitOfWork unitOfWork)
    {
        return new CampaignService(
            [new VipSegment()],
            new CampaignRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            new FakeTicketQuery(),
            new FakeEmployeeDirectory(),
            unitOfWork,
            Clock());
    }

    private static FixedClock Clock()
    {
        return new FixedClock(new DateTime(2026, 12, 5, 9, 0, 0));
    }

    private static CampaignDraft Draft()
    {
        return new CampaignDraft(
            "Tri ân cuối năm", "Giảm 10% giá phòng.", new DateTime(2026, 12, 10), new DateTime(2026, 12, 31),
            "VIP", ContactChannel.Email);
    }

    private static Employee Account(UnitOfWork unitOfWork, int employeeId)
    {
        return new EmployeeRepository(unitOfWork).FindById(employeeId)!;
    }
}
