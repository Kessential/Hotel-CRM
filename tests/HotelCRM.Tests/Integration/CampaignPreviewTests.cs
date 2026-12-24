using HotelCRM.BLL.Queries;
using HotelCRM.BLL.Segments;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Tests.Fakes;
using HotelCRM.Tests.Tickets;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

public class CampaignPreviewTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Create_EligibilityChangedAfterPreview_RechecksBeforeSaving(bool removeEveryone)
    {
        using var database = new TestDatabase();
        using UnitOfWork writer = database.CreateUnitOfWork();
        var campaigns = new CampaignRepository(writer);
        var service = new CampaignService(
            [new VipSegment()], campaigns, new CustomerRepository(writer),
            new TicketQuery(CustomerCareTestRows.NewTicketRepository(writer), TicketTestData.Factories()),
            new FakeEmployeeDirectory(), writer, new FixedClock(new DateTime(2026, 12, 5)));
        var manager = new EmployeeRepository(writer).FindById(2)!;
        var draft = new CampaignDraft("Tri ân", "Giảm 10%", new DateTime(2026, 12, 10),
            new DateTime(2026, 12, 31), "VIP", ContactChannel.Email);
        var ids = service.PreviewTargets(manager, draft.SegmentCode, draft.StartDate)
            .Customers.Select(c => c.CustomerId).ToArray();
        Assert.Contains(1, ids);
        Assert.Contains(2, ids);
        Assert.Contains(3, ids);
        int before = campaigns.GetAll().Count;

        // Another session changes eligibility while the manager is reviewing the list.
        using (var other = new SqliteConnection(database.ConnectionString))
        {
            other.Open();
            using var command = other.CreateCommand();
            command.CommandText = """
                UPDATE customers SET MarketingConsent = 0 WHERE Id = 1 OR ($all AND Id <> 2);
                INSERT INTO tickets (Type, CustomerId, Title, Priority, CreatedById, CreatedAt, DueAt)
                VALUES ('Complaint', 2, 'Khiếu nại mới', 'Medium', 1, '2026-12-05 09:00:00', '2026-12-06 09:00:00');
                """;
            command.Parameters.AddWithValue("$all", removeEveryone);
            command.ExecuteNonQuery();
        }

        if (removeEveryone)
        {
            Assert.Throws<BusinessRuleException>(() => service.Create(manager, draft, ids));
            using UnitOfWork check = database.CreateUnitOfWork();
            Assert.Equal(before, new CampaignRepository(check).GetAll().Count);
            return;
        }

        CampaignCreated result = service.Create(manager, draft, ids);
        Assert.Equal(ids.Length - 2, result.TargetCount);
        Assert.Equal([(1, CampaignExclusion.NoConsent), (2, CampaignExclusion.OpenComplaint)],
            result.Excluded.OrderBy(e => e.CustomerId).Select(e => (e.CustomerId, e.Reason)));
        using UnitOfWork reader = database.CreateUnitOfWork();
        var saved = new CampaignRepository(reader).FindById(result.Id)!;
        Assert.Equal(ids.Except([1, 2]).Order(), saved.Targets.Select(t => t.CustomerId).Order());
    }
}
