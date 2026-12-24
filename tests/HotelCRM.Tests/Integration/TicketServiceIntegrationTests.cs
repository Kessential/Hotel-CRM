using HotelCRM.BLL.Observers;
using HotelCRM.BLL.Queries;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Tests.Fakes;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Flow L2 (UC04 C, Q1, Q12) end to end: <see cref="TicketService.Close"/> with the classes of both subsystems wired
/// as <c>Program.cs</c> wires them, on the seeded temporary database (10-kiem-thu.md TC1-11, TC1-12).
/// Hand values from seed.sql: ticket 30 is a complaint of customer 5, Resolved on 24/11/2026 10:00, with 4 log lines
/// (Create, Assign, Start, Resolve) and no points line or interaction tied to it. A complaint gives 50 goodwill points
/// (Q12). The manager is employee 2 (Trần Thị Mai).
/// </summary>
public class TicketServiceIntegrationTests
{
    private const int TicketId = 30;
    private const int CustomerId = 5;
    private const int ManagerId = 2;

    // The day after the resolution, inside the reopen window: closing is allowed.
    private static readonly DateTime Now = new(2026, 11, 25, 9, 0, 0);

    [Fact]
    [Trait("TC", "TC1-11")]
    public void Close_ResolvedComplaint_ClosesLogsAndRunsBothObserversInOneTransaction()
    {
        // Arrange
        using var database = new TestDatabase();

        // Act
        using (UnitOfWork unitOfWork = database.CreateUnitOfWork())
        {
            TicketService service = NewService(unitOfWork, extraObserver: null);
            service.Close(TicketServiceTestSetup.Account(unitOfWork, ManagerId), TicketId);
        }

        // Assert: read back on a connection of its own, after the unit of work is gone.
        Assert.Equal(1, Scalar(database, $"""
            SELECT COUNT(*) FROM tickets
            WHERE Id = {TicketId} AND State = 'Closed' AND ClosedAt = '2026-11-25 09:00:00';
            """));
        Assert.Equal(5, Scalar(database, $"SELECT COUNT(*) FROM ticket_logs WHERE TicketId = {TicketId};"));
        Assert.Equal(1, Scalar(database, $"""
            SELECT COUNT(*) FROM ticket_logs
            WHERE TicketId = {TicketId} AND EmployeeId = {ManagerId} AND Action = 'Close'
              AND FromState = 'Resolved' AND ToState = 'Closed' AND At = '2026-11-25 09:00:00';
            """));
        Assert.Equal(1, Scalar(database, $"""
            SELECT COUNT(*) FROM point_transactions
            WHERE TicketId = {TicketId} AND CustomerId = {CustomerId} AND Points = 50 AND Reason = 'Goodwill'
              AND CreatedAt = '2026-11-25 09:00:00';
            """));
        Assert.Equal(1, Scalar(database, $"""
            SELECT COUNT(*) FROM interactions
            WHERE TicketId = {TicketId} AND CustomerId = {CustomerId} AND Channel = 'System' AND EmployeeId IS NULL;
            """));
    }

    [Fact]
    [Trait("TC", "TC1-12")]
    public void Close_ObserverThrows_RollsBackTicketLogAndPoints()
    {
        // Arrange
        using var database = new TestDatabase();
        long logs = Scalar(database, "SELECT COUNT(*) FROM ticket_logs;");
        long points = Scalar(database, "SELECT COUNT(*) FROM point_transactions;");
        long interactions = Scalar(database, "SELECT COUNT(*) FROM interactions;");
        Exception? thrown;

        // Act
        using (UnitOfWork unitOfWork = database.CreateUnitOfWork())
        {
            TicketService service = NewService(unitOfWork, new ThrowingTicketObserver());
            var manager = TicketServiceTestSetup.Account(unitOfWork, ManagerId);
            thrown = Record.Exception(() => service.Close(manager, TicketId));
        }

        // Assert
        Assert.IsType<InvalidOperationException>(thrown);
        Assert.Equal(ThrowingTicketObserver.Message, thrown.Message);
        Assert.Equal(1, Scalar(database, $"""
            SELECT COUNT(*) FROM tickets WHERE Id = {TicketId} AND State = 'Resolved' AND ClosedAt IS NULL;
            """));
        Assert.Equal(logs, Scalar(database, "SELECT COUNT(*) FROM ticket_logs;"));
        // The goodwill observer ran before the failing one: its line is gone with the rollback.
        Assert.Equal(points, Scalar(database, "SELECT COUNT(*) FROM point_transactions;"));
        Assert.Equal(interactions, Scalar(database, "SELECT COUNT(*) FROM interactions;"));
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(9, false)]
    public void Close_GoodwillAtLifetimeLimit_CommitsOrRollsBackTogether(int remaining, bool succeeds)
    {
        using var database = new TestDatabase();
        const string earned = "SELECT SUM(Points) FROM point_transactions WHERE CustomerId = 5 AND Reason IN ('Stay', 'Goodwill')";
        long initial = int.MaxValue - remaining;
        CustomerCareTestRows.Run(database, $"""
            UPDATE tickets SET Type = 'ServiceRequest' WHERE Id = {TicketId};
            UPDATE customers SET Tier = 'VIP' WHERE Id = {CustomerId};
            UPDATE point_transactions SET Points = Points + {initial} - ({earned}) WHERE Id = 8;
            """);
        Assert.Equal(initial, Scalar(database, earned));

        using (UnitOfWork unitOfWork = database.CreateUnitOfWork())
        {
            var service = NewService(unitOfWork, null);
            var manager = TicketServiceTestSetup.Account(unitOfWork, ManagerId);
            if (succeeds)
            {
                service.Close(manager, TicketId);
            }
            else
            {
                Assert.Throws<BusinessRuleException>(() => service.Close(manager, TicketId));
            }
        }

        string state = succeeds ? "State = 'Closed' AND ClosedAt IS NOT NULL" : "State = 'Resolved' AND ClosedAt IS NULL";
        Assert.Equal(1, Scalar(database, $"SELECT COUNT(*) FROM tickets WHERE Id = {TicketId} AND {state}"));
        long added = succeeds ? 1 : 0;
        Assert.Equal(initial + added * 10, Scalar(database, earned));
        Assert.Equal(4 + added, Scalar(database, $"SELECT COUNT(*) FROM ticket_logs WHERE TicketId = {TicketId}"));
        Assert.Equal(added, Scalar(database, $"SELECT COUNT(*) FROM point_transactions WHERE TicketId = {TicketId}"));
        Assert.Equal(added, Scalar(database, $"SELECT COUNT(*) FROM interactions WHERE TicketId = {TicketId}"));
    }

    // The ticket service as Program.cs builds it: the real customer directory, stay lookup and the two observers of
    // the customer subsystem, in the order of Program.cs (points, then interaction), all on one unit of work.
    // TC1-12 puts its failing observer between the two.
    private static TicketService NewService(UnitOfWork unitOfWork, ITicketObserver? extraObserver)
    {
        var customers = new CustomerRepository(unitOfWork);
        var observers = new List<ITicketObserver>
        {
            new GoodwillPointsObserver(customers, new PointTransactionRepository(unitOfWork)),
        };
        if (extraObserver is not null)
        {
            observers.Add(extraObserver);
        }

        observers.Add(new InteractionLogger(new InteractionRepository(unitOfWork)));
        return new TicketService(
            CustomerCareTestRows.NewTicketRepository(unitOfWork),
            new EmployeeRepository(unitOfWork),
            new DepartmentRepository(unitOfWork),
            TicketTestData.Factories(),
            observers,
            new CustomerDirectory(customers),
            new StayLookup(new RoomRepository(unitOfWork), new BookingRepository(unitOfWork)),
            unitOfWork,
            new FixedClock(Now),
            new BusinessSettings(TicketTestData.MaxActive, TicketTestData.ReopenDays));
    }

    private static long Scalar(TestDatabase database, string sql)
    {
        return CustomerCareTestRows.Scalar(database, sql);
    }
}
