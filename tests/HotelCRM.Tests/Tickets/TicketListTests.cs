using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Tickets;

/// <summary>
/// What <see cref="TicketService.Search"/> (frm103) and <see cref="TicketService.GetTodoList"/> (frm001) add to
/// the tickets the repository returns. The queries themselves are checked on the real repository.
/// </summary>
public class TicketListTests
{
    private const int FirstCustomer = 5;
    private const int SecondCustomer = 6;
    private const int RoomId = 305;

    private readonly FakeTicketRepository _tickets = new();
    private readonly FakeCustomerDirectory _customers = new();
    private readonly FakeStayLookup _stays = new();

    public TicketListTests()
    {
        _customers.Add(FirstCustomer, TicketTestData.Standard);
        _customers.Add(SecondCustomer, TicketTestData.Gold);
    }

    [Fact]
    public void Search_PageOfTickets_AddsNamesWithOneCallForTheWholePage()
    {
        // Arrange: three tickets of two customers; only the repair names a room.
        PageRequest page = new(1);
        TicketMatch[] matches =
        [
            new(Ticket(1, FirstCustomer, new OpenState()), null),
            new(Repair(2, SecondCustomer), "Trần Văn Bình"),
            new(Ticket(3, FirstCustomer, new OpenState()), null),
        ];
        _tickets.SearchResult = new(new PagedResult<TicketMatch>(matches, 13, page), OverdueCount: 4);

        // Act
        TicketSearchResult<TicketRow> result = Service().Search(TicketTestData.An(), new TicketFilter(), page);

        // Assert
        Assert.Equal(new[] { 1, 2, 3 }, result.Rows.Items.Select(row => row.Ticket.Id));
        Assert.Equal(13, result.Rows.TotalCount);
        Assert.Equal(4, result.OverdueCount);
        TicketRow repair = result.Rows.Items[1];
        Assert.Equal("Sửa chữa", repair.TypeName);
        Assert.Equal("Customer 6", repair.Customer.FullName);
        Assert.Equal("305", repair.RoomNumber);
        Assert.Equal("Trần Văn Bình", repair.AgentName);
        Assert.Equal("Khiếu nại", result.Rows.Items[0].TypeName);
        Assert.Null(result.Rows.Items[0].RoomNumber);
        Assert.Null(result.Rows.Items[0].AgentName);
        Assert.Equal(new[] { FirstCustomer, SecondCustomer }, Assert.Single(_customers.SummaryRequests));
        Assert.Equal(new[] { RoomId }, Assert.Single(_stays.RoomNumberRequests));
    }

    [Fact]
    public void Search_Keyword_PassesTheMatchingCustomersAndTheClockTime()
    {
        // Arrange: the fake customers are named "Customer {id}".
        PageRequest page = new(2, 10, "due");
        TicketFilter filter = new(Keyword: "Customer 6");
        _tickets.SearchResult = new(new PagedResult<TicketMatch>([], 0, page), OverdueCount: 0);

        // Act
        TicketSearchResult<TicketRow> result = Service().Search(TicketTestData.An(), filter, page);

        // Assert
        var searched = _tickets.Searched!.Value;
        Assert.Same(filter, searched.Filter);
        Assert.Equal(new[] { SecondCustomer }, searched.KeywordCustomers);
        Assert.Equal(TicketTestData.Now, searched.Now);
        Assert.Same(page, searched.Page);
        Assert.Empty(result.Rows.Items);
    }

    [Fact]
    public void GetTodoList_Manager_ListsUnassignedThenOverdueThenAwaitingClosure()
    {
        // Arrange: in the repository's order (earliest deadline first). Ticket 4 is unassigned and also past its
        // deadline at 20/11/2026 08:00: it is listed once, as unassigned.
        _tickets.ForFollowUp.AddRange(
        [
            Ticket(1, FirstCustomer, new ResolvedState(), TicketTestData.AnId, dueDay: 17),
            Ticket(2, SecondCustomer, new InProgressState(), TicketTestData.AnId, dueDay: 18),
            Ticket(4, FirstCustomer, new OpenState(), dueDay: 19),
            Ticket(3, FirstCustomer, new OpenState(), TicketTestData.BinhId, dueDay: 19),
            Ticket(5, SecondCustomer, new OpenState(), dueDay: 21),
        ]);

        // Act
        IReadOnlyList<TodoTicketRow> rows = Service().GetTodoList(Manager());

        // Assert
        Assert.Equal(
            new[]
            {
                (4, TodoReason.Unassigned),
                (5, TodoReason.Unassigned),
                (2, TodoReason.Overdue),
                (3, TodoReason.Overdue),
                (1, TodoReason.AwaitingClosure),
            },
            rows.Select(row => (row.Ticket.Id, row.Reason)));
        Assert.Equal("Customer 6", rows[1].CustomerName);
        Assert.Equal(TicketTestData.Now, _tickets.FollowUpAsOf);
        Assert.Single(_customers.SummaryRequests);
    }

    [Fact]
    public void GetTodoList_Agent_ListsOnlyTheTicketsAssignedToThem()
    {
        // Arrange
        _tickets.ActiveByAgent[TicketTestData.AnId] =
            [Ticket(7, SecondCustomer, new InProgressState(), TicketTestData.AnId, dueDay: 19)];
        _tickets.ForFollowUp.Add(Ticket(8, FirstCustomer, new OpenState()));

        // Act
        IReadOnlyList<TodoTicketRow> rows = Service().GetTodoList(TicketTestData.An());

        // Assert
        TodoTicketRow row = Assert.Single(rows);
        Assert.Equal(7, row.Ticket.Id);
        Assert.Equal(TodoReason.Assigned, row.Reason);
        Assert.Equal("Customer 6", row.CustomerName);
        Assert.Null(_tickets.FollowUpAsOf);
    }

    private TicketService Service()
    {
        return new TicketService(
            _tickets,
            new FakeEmployeeRepository(),
            new FakeDepartmentRepository(),
            TicketTestData.Factories(),
            Array.Empty<ITicketObserver>(),
            _customers,
            _stays,
            new FakeUnitOfWork(),
            new FixedClock(TicketTestData.Now),
            new BusinessSettings(TicketTestData.MaxActive, TicketTestData.ReopenDays));
    }

    // A complaint filed 16/11/2026, due at 07:00 on the given day of November.
    private static SupportTicket Ticket(
        int id, int customerId, TicketState state, int? agentId = null, int dueDay = 21)
    {
        return ComplaintTicket.Restore(Snapshot(id, customerId, null, state, agentId, dueDay));
    }

    private static SupportTicket Repair(int id, int customerId)
    {
        return MaintenanceTicket.Restore(Snapshot(id, customerId, RoomId, new OpenState(), TicketTestData.BinhId, 21));
    }

    private static TicketSnapshot Snapshot(
        int id, int customerId, int? roomId, TicketState state, int? agentId, int dueDay)
    {
        DateTime createdAt = new(2026, 11, 16, 8, 0, 0);
        bool resolved = state is ResolvedState;
        return new TicketSnapshot(
            id, customerId, roomId, $"Phiếu {id}", "Mô tả", TicketPriority.Medium, state, agentId,
            TicketTestData.ManagerId, createdAt, new DateTime(2026, 11, dueDay, 7, 0, 0),
            resolved ? createdAt.AddHours(1) : null, resolved ? "Đã xử lý" : null, null);
    }

    private static Manager Manager()
    {
        return new Manager(
            TicketTestData.ManagerId, "Trần Thị Mai", "0901000002", "quanly@hotel.example", "quanly", "hash", "salt",
            new Department(1, "GUEST", "Quan hệ khách hàng"));
    }
}
