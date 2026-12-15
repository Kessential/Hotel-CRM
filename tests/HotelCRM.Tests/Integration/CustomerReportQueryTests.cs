using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks the report queries R3, R4 and TV2's part of R5 against the hand tables of <c>10-kiem-thu.md</c>
/// sections 5.3 and 5.5, on <see cref="CustomerReportTestData"/> (P3, TV2). The full R5 case with the ticket and
/// survey columns is TC2-13 on <c>DashboardService</c> (P4); these are not among the four cases of PLAN 5.8.
/// </summary>
public class CustomerReportQueryTests
{
    [Fact]
    public void GetCustomerSpending_HandTableR5_StaysAndSpendingAtFixedPrices()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var query = new CustomerReportQuery(unitOfWork);

        // Act
        IReadOnlyList<CustomerSpendingRow> rows = query.GetCustomerSpending(null, null);

        // Assert (5.3): An 2 stays 6,600,000 (not 7,500,000 at today's price, not + B3); Bình 2 stays 1,600,000
        // (not + B5); Chi a row of zeros.
        Assert.Equal(
            [
                new CustomerSpendingRow(1, "Nguyễn Văn An", "Gold", 2, 6600000m),
                new CustomerSpendingRow(2, "Trần Thị Bình", "Silver", 2, 1600000m),
                new CustomerSpendingRow(3, "Lê Minh Chi", "Standard", 0, 0m),
            ],
            rows);
        Assert.Equal(4, rows.Sum(row => row.StayCount));
        Assert.Equal(8200000m, rows.Sum(row => row.TotalSpent));
    }

    [Fact]
    public void GetCustomerSpending_TierFilter_OnlyThatTier()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var query = new CustomerReportQuery(unitOfWork);

        // Act
        IReadOnlyList<CustomerSpendingRow> rows = query.GetCustomerSpending(null, "Silver");

        // Assert
        CustomerSpendingRow row = Assert.Single(rows);
        Assert.Equal(2, row.CustomerId);
    }

    [Fact]
    public void GetCustomerSpending_KeywordWithoutStays_StillOneRowOfZeros()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var query = new CustomerReportQuery(unitOfWork);

        // Act
        IReadOnlyList<CustomerSpendingRow> rows = query.GetCustomerSpending("chi@test", null);

        // Assert
        Assert.Equal([new CustomerSpendingRow(3, "Lê Minh Chi", "Standard", 0, 0m)], rows);
    }

    [Fact]
    public void GetCheckedOutBookings_HandDataR5_LeavesOutCancelledAndInHouse()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var query = new CustomerReportQuery(unitOfWork);

        // Act
        IReadOnlyList<CheckedOutBookingRow> rows = query.GetCheckedOutBookings();

        // Assert (5.2): B3 is cancelled and B5 is in house.
        Assert.Equal(
            [
                new CheckedOutBookingRow(1, 1),
                new CheckedOutBookingRow(2, 1),
                new CheckedOutBookingRow(4, 2),
                new CheckedOutBookingRow(6, 2),
            ],
            rows);
    }

    [Fact]
    public void GetTierReport_NoDateRange_HandTableR3()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var query = new CustomerReportQuery(unitOfWork);

        // Act
        IReadOnlyList<TierReportRow> rows = query.GetTierReport(null, null);

        // Assert (5.5, table 1): Bình's only redemption is cancelled, so it counts 0; VIP has a row of zeros.
        Assert.Equal(
            [
                new TierReportRow("Standard", 1, 0m, 0, 0),
                new TierReportRow("Silver", 1, 1600000m, 160, 0),
                new TierReportRow("Gold", 1, 6600000m, 660, 200),
                new TierReportRow("VIP", 0, 0m, 0, 0),
            ],
            rows);
    }

    [Fact]
    public void GetTierReport_NovemberFirstToTwentySecond_RangeLimitsMoneyAndPointsNotCustomers()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var query = new CustomerReportQuery(unitOfWork);

        // Act
        IReadOnlyList<TierReportRow> rows = query.GetTierReport(new DateTime(2026, 11, 1), new DateTime(2026, 11, 22));

        // Assert (5.5, table 2): B1 and its points (04/10) fall out; Bình's redemption of 22/11 is cancelled on
        // 23/11, after the range, and still counts 0.
        Assert.Equal(
            [
                new TierReportRow("Standard", 1, 0m, 0, 0),
                new TierReportRow("Silver", 1, 1600000m, 160, 0),
                new TierReportRow("Gold", 1, 3000000m, 300, 200),
                new TierReportRow("VIP", 0, 0m, 0, 0),
            ],
            rows);
    }

    [Fact]
    public void GetTierReport_RangeWithOnlyTheCancelDay_RedeemedPointsNotNegative()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var query = new CustomerReportQuery(unitOfWork);

        // Act
        IReadOnlyList<TierReportRow> rows = query.GetTierReport(new DateTime(2026, 11, 23), new DateTime(2026, 11, 23));

        // Assert (5.5): the refund line of 23/11 is neither earned nor redeemed points.
        Assert.Equal(
            [
                new TierReportRow("Standard", 1, 0m, 0, 0),
                new TierReportRow("Silver", 1, 0m, 0, 0),
                new TierReportRow("Gold", 1, 0m, 0, 0),
                new TierReportRow("VIP", 0, 0m, 0, 0),
            ],
            rows);
    }

    [Fact]
    public void GetTierReport_SingleDayRange_WholeLastDayCounted()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var query = new CustomerReportQuery(unitOfWork);

        // Act
        IReadOnlyList<TierReportRow> redemptionDay = query.GetTierReport(new DateTime(2026, 11, 15), new DateTime(2026, 11, 15));
        IReadOnlyList<TierReportRow> checkOutDay = query.GetTierReport(new DateTime(2026, 11, 21), new DateTime(2026, 11, 21));

        // Assert (5.5): An's redemption of 15/11 10:00; Bình's check-out and stay points of 21/11 11:00.
        Assert.Equal(new TierReportRow("Gold", 1, 0m, 0, 200), redemptionDay[2]);
        Assert.Equal(new TierReportRow("Silver", 1, 800000m, 80, 0), checkOutDay[1]);
    }

    [Fact]
    public void GetReport_NoDateRange_HandTableR4()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CampaignRepository(unitOfWork);

        // Act
        IReadOnlyList<CampaignReportRow> rows = repository.GetReport(null, null);

        // Assert (5.5, table 3)
        Assert.Equal([3, 2, 1], rows.Select(row => row.Id));
        CampaignReportRow birthday = rows[2];
        Assert.Equal((3, 2, 1, 1), (birthday.TargetCount, birthday.ResponseCount, birthday.InterestedCount, birthday.BookedCount));
        Assert.Equal(2m / 3m, birthday.ResponseRate);
        Assert.Equal(1m / 3m, birthday.BookingRate);
        CampaignReportRow vip = rows[1];
        Assert.Equal((1, 1, 0, 0), (vip.TargetCount, vip.ResponseCount, vip.InterestedCount, vip.BookedCount));
        Assert.Equal(1m, vip.ResponseRate);
        CampaignReportRow empty = rows[0];
        Assert.Equal((0, 0, 0, 0), (empty.TargetCount, empty.ResponseCount, empty.InterestedCount, empty.BookedCount));
        Assert.Equal(0m, empty.ResponseRate);
        Assert.Equal(0m, empty.BookingRate);
    }

    [Fact]
    public void GetReport_StartDateRange_OnlyCampaignsStartingInIt()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CampaignRepository(unitOfWork);

        // Act: 20/11 is the start of campaign 2, included; campaign 3 starts on 01/12.
        IReadOnlyList<CampaignReportRow> rows = repository.GetReport(new DateTime(2026, 10, 2), new DateTime(2026, 11, 20));

        // Assert
        Assert.Equal([2], rows.Select(row => row.Id));
    }
}
