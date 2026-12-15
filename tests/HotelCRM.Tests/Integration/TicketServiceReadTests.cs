using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Tickets;
using HotelCRM.Tests.Tickets;
using static HotelCRM.Tests.Integration.TicketServiceTestSetup;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks, on a temporary database, of the queries <see cref="TicketService"/> uses (P3-M4); not one of
/// the four integration cases of PLAN 5.8. Seed agents: An (4) in GUEST, Bình (5) in HOUSE, nobody in ENG.
/// </summary>
public class TicketServiceReadTests
{
    [Fact]
    public void AutoAssign_Complaint_GivesItToTheGuestRelationsAgent()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketService service = NewService(unitOfWork);
        int id = service.CreateTicket(Account(unitOfWork, ReceptionistId), new NewTicketRequest(
            ComplaintTicket.TypeKey, CustomerCareTestRows.CustomerId, null,
            "Phòng ồn", "Phòng bên cạnh mở nhạc to cả đêm.", TicketPriority.Medium));

        // Act
        service.AutoAssign(Account(unitOfWork, AdminId), id);

        // Assert
        Assert.Equal(1, CustomerCareTestRows.Scalar(
            database, $"SELECT COUNT(*) FROM tickets WHERE Id = {id} AND AssignedAgentId = 4 AND State = 'Open';"));
        Assert.Equal(2, CustomerCareTestRows.Scalar(database, $"SELECT COUNT(*) FROM ticket_logs WHERE TicketId = {id};"));
    }

    [Fact]
    public void AutoAssign_DepartmentWithoutAgent_ThrowsBusinessRule()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            INSERT INTO tickets (Id, Type, CustomerId, RoomId, Title, Priority, State, CreatedById, CreatedAt, DueAt)
            VALUES (9001, 'Maintenance', 9001, 9001, 'Hỏng đèn', 'Medium', 'Open', 2, '2026-11-20 08:00:00', '2026-11-20 20:00:00');
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketService service = NewService(unitOfWork);

        // Act
        var exception = Assert.Throws<BusinessRuleException>(
            () => service.AutoAssign(Account(unitOfWork, AdminId), 9001));

        // Assert
        Assert.Equal("Bộ phận Kỹ thuật không còn nhân viên nào nhận thêm được phiếu yêu cầu.", exception.Message);
    }

    [Fact]
    public void AssignManually_LockedAgent_ThrowsNotFound()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            UPDATE employees SET IsActive = 0 WHERE Id = 5;
            INSERT INTO tickets (Id, Type, CustomerId, Title, Priority, State, CreatedById, CreatedAt, DueAt)
            VALUES (9001, 'Complaint', 9001, 'Phòng ồn', 'Medium', 'Open', 2, '2026-11-20 08:00:00', '2026-11-21 08:00:00');
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketService service = NewService(unitOfWork);

        // Act
        var exception = Assert.Throws<BusinessRuleException>(
            () => service.AssignManually(Account(unitOfWork, AdminId), 9001, TicketTestData.BinhId));

        // Assert
        Assert.Equal("Không tìm thấy nhân viên CSKH 5.", exception.Message);
    }

    [Fact]
    public void GetDetail_AssignedTicket_ReturnsLogNewestFirstAndAgentLoads()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            INSERT INTO tickets (Id, Type, CustomerId, Title, Priority, State, AssignedAgentId, CreatedById, CreatedAt, DueAt)
            VALUES (9001, 'Complaint', 9001, 'Phòng ồn', 'Medium', 'InProgress', 4, 3, '2026-11-20 08:00:00', '2026-11-21 08:00:00');
            INSERT INTO ticket_logs (TicketId, EmployeeId, Action, FromState, ToState, Note, At)
            VALUES (9001, 3, 'Create', NULL,   'Open',       '', '2026-11-20 08:00:00'),
                   (9001, 4, 'Start',  'Open', 'InProgress', '', '2026-11-20 09:00:00');
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        TicketDetail detail = NewService(unitOfWork).GetDetail(Account(unitOfWork, ReceptionistId), 9001);

        // Assert
        Assert.Equal("Khiếu nại", detail.TypeName);
        Assert.Equal("Nguyễn Văn An", detail.AssignedAgentName);
        Assert.Null(detail.RoomNumber);
        Assert.Equal(new[] { TicketAction.Start, TicketAction.Create }, detail.Log.Select(line => line.Action));
        Assert.Equal("Nguyễn Văn An", detail.Log[0].EmployeeName);
        Assert.Null(detail.Log[1].FromState);
        // Ordered by department: Buồng phòng (Bình, 0) before Quan hệ khách hàng (An, 1).
        Assert.Equal(
            new[]
            {
                new AgentLoadRow(5, "Trần Văn Bình", "Buồng phòng", 0),
                new AgentLoadRow(4, "Nguyễn Văn An", "Quan hệ khách hàng", 1),
            },
            detail.Agents);
    }

    [Fact]
    public void GetHomeStats_MixedTickets_MatchesTheHandCount()
    {
        // Arrange: now 22/11/2026 09:00, so the 30 days start 23/10/2026 09:00.
        // 9001 Open, due 08:00 today → not closed, overdue. 9002 Open, due exactly now → not closed.
        // 9003 InProgress, due tomorrow → not closed. 9004 Resolved exactly on its deadline → not closed,
        // resolved, on time. 9005 Closed, resolved one hour late → resolved. 9006 Closed, resolved one minute
        // before the period → in none. 9007 reopened (InProgress), past due → not closed, overdue, not resolved.
        using var database = new TestDatabase();
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            INSERT INTO tickets (Id, Type, CustomerId, RoomId, Title, Priority, State, AssignedAgentId, CreatedById,
                                 CreatedAt, DueAt, ResolvedAt, ResolutionNote, ClosedAt)
            VALUES (9001, 'Complaint',      9001, NULL, 'a', 'Medium', 'Open',       NULL, 2, '2026-11-21 08:00:00', '2026-11-22 08:00:00', NULL, NULL, NULL),
                   (9002, 'Complaint',      9001, NULL, 'b', 'Medium', 'Open',       NULL, 2, '2026-11-21 09:00:00', '2026-11-22 09:00:00', NULL, NULL, NULL),
                   (9003, 'Complaint',      9001, NULL, 'c', 'Medium', 'InProgress', 4,    2, '2026-11-22 08:00:00', '2026-11-23 08:00:00', NULL, NULL, NULL),
                   (9004, 'ServiceRequest', 9001, NULL, 'd', 'Medium', 'Resolved',   4,    2, '2026-11-20 02:00:00', '2026-11-20 10:00:00', '2026-11-20 10:00:00', 'x', NULL),
                   (9005, 'ServiceRequest', 9001, NULL, 'e', 'Medium', 'Closed',     4,    2, '2026-11-21 02:00:00', '2026-11-21 10:00:00', '2026-11-21 11:00:00', 'x', '2026-11-21 12:00:00'),
                   (9006, 'Maintenance',    9001, 9001, 'f', 'Medium', 'Closed',     4,    2, '2026-10-22 08:00:00', '2026-10-24 08:00:00', '2026-10-23 08:59:00', 'x', '2026-10-23 10:00:00'),
                   (9007, 'Maintenance',    9001, 9001, 'g', 'Medium', 'InProgress', 4,    2, '2026-11-20 08:00:00', '2026-11-21 20:00:00', '2026-11-21 09:00:00', 'x', NULL);
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        TicketHomeStats stats = NewService(unitOfWork).GetHomeStats(Account(unitOfWork, ReceptionistId));

        // Assert
        Assert.Equal(5, stats.NotClosedCount);
        Assert.Equal(2, stats.OverdueCount);
        Assert.Equal(2, stats.ResolvedCount);
        Assert.Equal(1, stats.ResolvedOnTimeCount);
        Assert.Equal(
            new Dictionary<string, int> { ["Complaint"] = 3, ["ServiceRequest"] = 2, ["Maintenance"] = 2 },
            stats.CountByType);
    }

    [Fact]
    public void GetHomeStats_NoTickets_ReturnsZeros()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        TicketHomeStats stats = new TicketRepository(unitOfWork, (_, _) => throw new NotSupportedException())
            .GetHomeStats(Now, Now.AddDays(-30));

        // Assert
        Assert.Equal(0, stats.NotClosedCount + stats.OverdueCount + stats.ResolvedCount + stats.ResolvedOnTimeCount);
        Assert.Empty(stats.CountByType);
    }
}
