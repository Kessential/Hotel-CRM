using System.Globalization;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Surveys;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks the [TV1] rows of <c>Database/seed.sql</c> (P3-M7) against the Domain: every ticket and survey loads
/// through its repository, and each ticket log is a chain of state changes that ends in the ticket's state.
/// Not one of the four integration cases of PLAN 5.8.
/// </summary>
public class SeedDataTests
{
    // Hand count in the seed: 28 Closed, 3 Resolved, 4 InProgress, 5 Open; 35 Completed and 5 Pending surveys.
    private const int SeedTickets = 40;
    private const int SeedSurveys = 40;
    private const int CriteriaCount = 5;

    private static readonly Dictionary<string, CustomerSlaProfile> Tiers = new()
    {
        ["Standard"] = TicketTestData.Standard,
        ["Silver"] = TicketTestData.Silver,
        ["Gold"] = TicketTestData.Gold,
        ["VIP"] = TicketTestData.Vip,
    };

    [Fact]
    public void Seed_EveryTicket_LoadsWithLogChainEndingInItsState()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketRepository repository = CustomerCareTestRows.NewTicketRepository(unitOfWork);
        var counts = new Dictionary<string, int>();

        for (int id = 1; id <= SeedTickets; id++)
        {
            // Act
            SupportTicket? ticket = repository.FindById(id);
            IReadOnlyList<TicketLogRow> log = repository.GetLog(id);

            // Assert: GetLog lists the newest line first, so the chain is read from the end.
            Assert.NotNull(ticket);
            TicketLogRow create = log[^1];
            Assert.Equal(TicketAction.Create, create.Action);
            Assert.Null(create.FromState);
            Assert.Equal(OpenState.StateName, create.ToState.Name);
            for (int line = log.Count - 2; line >= 0; line--)
            {
                Assert.Equal(log[line + 1].ToState.Name, log[line].FromState?.Name);
            }

            Assert.Equal(ticket.State.Name, log[0].ToState.Name);
            counts[ticket.State.Name] = counts.GetValueOrDefault(ticket.State.Name) + 1;
        }

        Assert.Null(repository.FindById(SeedTickets + 1));
        Assert.Equal(
            new Dictionary<string, int>
            {
                [ClosedState.StateName] = 28,
                [ResolvedState.StateName] = 3,
                [InProgressState.StateName] = 4,
                [OpenState.StateName] = 5,
            },
            counts);
    }

    [Theory]
    [InlineData(1, "Medium", "Gold", TicketPriority.High, "2026-09-09 01:40:00")]
    [InlineData(12, "High", "Silver", TicketPriority.High, "2026-10-05 18:58:00")]
    [InlineData(33, "Medium", "VIP", TicketPriority.Urgent, "2026-12-01 22:00:00")]
    public void Seed_TicketPriorityAndDueAt_MatchWhatTheFactoryComputes(
        int ticketId, string requested, string tierAtCreation, TicketPriority expectedPriority, string expectedDueAt)
    {
        // Arrange: the seed row, and the expected values from the hand count written above it in seed.sql.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        SupportTicket seeded = CustomerCareTestRows.NewTicketRepository(unitOfWork).FindById(ticketId)!;

        // Act: file the same ticket again, as TicketService.CreateTicket would have done at CreatedAt.
        SupportTicket filed = TicketTestData.Factories()[seeded.TypeName].Create(
            seeded.CustomerId,
            seeded.Title,
            seeded.Description,
            Enum.Parse<TicketPriority>(requested),
            Tiers[tierAtCreation],
            seeded.CreatedById,
            seeded.CreatedAt,
            seeded.RoomId);

        // Assert
        Assert.Equal(expectedPriority, seeded.Priority);
        Assert.Equal(DateTime.ParseExact(expectedDueAt, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), seeded.DueAt);
        Assert.Equal(seeded.Priority, filed.Priority);
        Assert.Equal(seeded.DueAt, filed.DueAt);
    }

    [Fact]
    public void Seed_EverySurvey_LoadsWithAllCriteriaOnlyWhenCompleted()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new SurveyRepository(unitOfWork);
        int completed = 0;

        for (int id = 1; id <= SeedSurveys; id++)
        {
            // Act
            SatisfactionSurvey? survey = repository.FindById(id);

            // Assert
            Assert.NotNull(survey);
            if (survey.Status == SurveyStatus.Completed)
            {
                completed++;
                Assert.Equal(CriteriaCount, survey.Answers.Count);
                Assert.True(survey.CompletedAt > survey.CreatedAt);
            }
            else
            {
                Assert.Empty(survey.Answers);
            }
        }

        Assert.Equal(35, completed);
    }
}
