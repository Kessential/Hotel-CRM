using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Customers;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>R3–R5 on the full seed used by frm207. Keep the hand-table cases separate.</summary>
public class CustomerReportConsistencyTests
{
    [Fact]
    public void GetTierReport_FullSeed_MatchesCustomerSpendingByTier()
    {
        using var database = new TestDatabase();
        using UnitOfWork work = database.CreateUnitOfWork();
        var query = new CustomerReportQuery(work);

        var tiers = query.GetTierReport(null, null);
        var customers = query.GetCustomerSpending(null, null);

        Assert.Equal(
            [
                new TierReportRow("Standard", 14, 38250000m, 4065, 0),
                new TierReportRow("Silver", 8, 96400000m, 9830, 2300),
                new TierReportRow("Gold", 5, 232500000m, 26180, 3200),
                new TierReportRow("VIP", 3, 345000000m, 46280, 15500),
            ],
            tiers);
        Assert.Equal(30, customers.Count);
        Assert.Equal(712150000m, customers.Sum(row => row.TotalSpent));
        foreach (TierReportRow tier in tiers)
        {
            var members = customers.Where(row => row.TierName == tier.TierName).ToList();
            Assert.Equal(tier.CustomerCount, members.Count);
            Assert.Equal(tier.TotalSpent, members.Sum(row => row.TotalSpent));
        }
    }

    [Fact]
    public void GetReport_DeclinedAnswer_CountsResponseWithoutInterestOrBooking()
    {
        using var database = new TestDatabase();
        // One of the three VIP targets has not answered. The other two are Interested and Booked.
        using (var connection = new SqliteConnection(database.ConnectionString))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE campaign_targets
                SET Response = 'Declined', RespondedAt = '2026-11-22 10:00:00', RecordedById = 2
                WHERE CampaignId = 3 AND Response IS NULL;
                """;
            Assert.Equal(1, command.ExecuteNonQuery());
        }

        using UnitOfWork work = database.CreateUnitOfWork();
        var day = new DateTime(2026, 11, 20);
        CampaignReportRow row = Assert.Single(new CampaignRepository(work).GetReport(day, day));

        Assert.Equal(3, row.Id);
        Assert.Equal((3, 3, 1, 1), (row.TargetCount, row.ResponseCount, row.InterestedCount, row.BookedCount));
        Assert.Equal(1m, row.ResponseRate);
        Assert.Equal(1m / 3m, row.BookingRate);
    }
}
