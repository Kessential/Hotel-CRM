using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Tickets;

/// <summary>
/// The tier and the agent <see cref="TicketService.GetTodoList"/> adds to each ticket for the list of frm104.
/// </summary>
public class TodoListNamesTests
{
    private const int CustomerId = 6;

    [Fact]
    public void GetTodoList_TicketsWithAndWithoutAgent_AddsTierAndAgentNamesWithOneQuery()
    {
        // Arrange: An holds two tickets, nobody holds the third.
        var tickets = new FakeTicketRepository();
        tickets.ForFollowUp.AddRange([Ticket(1, TicketTestData.AnId), Ticket(2, TicketTestData.AnId), Ticket(3, null)]);
        var customers = new FakeCustomerDirectory();
        customers.Add(CustomerId, TicketTestData.Standard);
        var employees = new FakeEmployeeRepository();
        employees.Put(TicketTestData.An());
        var manager = new Manager(
            TicketTestData.ManagerId, "Trần Thị Mai", "0901000002", "quanly@hotel.example", "quanly", "hash", "salt",
            new Department(1, "GUEST", "Quan hệ khách hàng"));
        var service = new TicketService(
            tickets,
            employees,
            new FakeDepartmentRepository(),
            TicketTestData.Factories(),
            Array.Empty<ITicketObserver>(),
            customers,
            new FakeStayLookup(),
            new FakeUnitOfWork(),
            new FixedClock(TicketTestData.Now),
            new BusinessSettings(TicketTestData.MaxActive, TicketTestData.ReopenDays));

        // Act
        IReadOnlyList<TodoTicketRow> rows = service.GetTodoList(manager);

        // Assert
        string an = TicketTestData.An().FullName;
        Assert.Equal(
            new (int, string?)[] { (3, null), (1, an), (2, an) },
            rows.Select(row => (row.Ticket.Id, row.AgentName)));
        Assert.All(rows, row => Assert.Equal("Standard", row.TierName)); // the tier the fake directory gives
        Assert.Equal(new[] { TicketTestData.AnId }, Assert.Single(employees.NameRequests));
    }

    // A complaint filed 16/11/2026 and past its deadline (18/11/2026 07:00) at the time of the test data.
    private static SupportTicket Ticket(int id, int? agentId)
    {
        return ComplaintTicket.Restore(new TicketSnapshot(
            id, CustomerId, null, $"Phiếu {id}", "Mô tả", TicketPriority.Medium, new OpenState(), agentId,
            TicketTestData.ManagerId, new DateTime(2026, 11, 16, 8, 0, 0), new DateTime(2026, 11, 18, 7, 0, 0),
            null, null, null));
    }
}
