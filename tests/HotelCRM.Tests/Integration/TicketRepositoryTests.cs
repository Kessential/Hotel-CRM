using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of <see cref="TicketRepository"/> on a temporary database (P3-M3); not one of the four
/// integration cases of PLAN 5.8.
/// </summary>
public class TicketRepositoryTests
{
    [Fact]
    public void Add_NewMaintenanceTicket_SavesTicketAndCreateLogLine()
    {
        // Arrange: Maintenance, Medium, Standard tier → due 12 × 1.0 × 1.0 = 12 h after 20/11/2026 08:00.
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketRepository repository = CustomerCareTestRows.NewTicketRepository(unitOfWork);
        SupportTicket ticket = TicketTestData.Factories()[MaintenanceTicket.TypeKey].Create(
            CustomerCareTestRows.CustomerId,
            "Điều hòa không lạnh",
            "Phòng 9901 nóng từ tối qua.",
            TicketPriority.Medium,
            TicketTestData.Standard,
            TicketTestData.ManagerId,
            TicketTestData.Now,
            CustomerCareTestRows.RoomId);

        // Act
        int id = repository.Add(ticket);
        SupportTicket? saved = repository.FindById(id);

        // Assert
        Assert.NotNull(saved);
        Assert.IsType<MaintenanceTicket>(saved);
        Assert.Equal(id, saved.Id);
        Assert.Equal(CustomerCareTestRows.RoomId, saved.RoomId);
        Assert.Equal(TicketPriority.Medium, saved.Priority);
        Assert.Equal(OpenState.StateName, saved.State.Name);
        Assert.Null(saved.AssignedAgentId);
        Assert.Equal(new DateTime(2026, 11, 20, 20, 0, 0), saved.DueAt);
        Assert.Equal(1, CustomerCareTestRows.Scalar(database, $"""
            SELECT COUNT(*) FROM ticket_logs
            WHERE TicketId = {id} AND EmployeeId = {TicketTestData.ManagerId} AND Action = 'Create'
              AND FromState IS NULL AND ToState = 'Open' AND At = '2026-11-20 08:00:00';
            """));
    }

    [Fact]
    public void Update_AfterAssignAndStart_SavesStateAgentAndLogLine()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketRepository repository = CustomerCareTestRows.NewTicketRepository(unitOfWork);
        int id = repository.Add(TicketTestData.Factories()[ComplaintTicket.TypeKey].Create(
            CustomerCareTestRows.CustomerId,
            "Phòng ồn",
            "Phòng bên cạnh mở nhạc to cả đêm.",
            TicketPriority.High,
            TicketTestData.Standard,
            TicketTestData.ManagerId,
            TicketTestData.Now,
            roomId: null));
        DateTime startedAt = TicketTestData.Now.AddHours(1);

        // Act: what the ticket service will do, in one transaction.
        unitOfWork.Execute(() =>
        {
            SupportTicket ticket = repository.FindById(id)!;
            ticket.AssignTo(TicketTestData.An(), activeCount: 0, TicketTestData.MaxActive);
            ticket.Start(startedAt);
            repository.Update(ticket);
            repository.AddLog(new TicketLog(
                id, TicketTestData.AnId, TicketAction.Start, new OpenState(), ticket.State, string.Empty, startedAt));
        });
        SupportTicket? saved = repository.FindById(id);

        // Assert
        Assert.Equal(InProgressState.StateName, saved!.State.Name);
        Assert.Equal(TicketTestData.AnId, saved.AssignedAgentId);
        Assert.Equal(2, CustomerCareTestRows.Scalar(database, $"SELECT COUNT(*) FROM ticket_logs WHERE TicketId = {id};"));
    }

    [Fact]
    public void FindById_TypeWithoutFactory_ThrowsBusinessRuleException()
    {
        // Arrange: a kind no factory is registered for (the Live OCP ticket before its factory exists).
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            INSERT INTO tickets (Id, Type, CustomerId, Title, Priority, State, CreatedById, CreatedAt, DueAt)
            VALUES (9001, 'LostItem', 9001, 'Quên ví', 'Medium', 'Open', 2, '2026-11-20 08:00:00', '2026-11-20 12:00:00');
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketRepository repository = CustomerCareTestRows.NewTicketRepository(unitOfWork);

        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => repository.FindById(9001));

        // Assert
        Assert.Equal("Không tìm thấy loại phiếu yêu cầu đã chọn.", exception.Message);
    }

    [Fact]
    public void CountActiveTicketsByAgent_Department_CountsOpenAndInProgressOfActiveAgents()
    {
        // Arrange: department QA with agents 9001 (Open + InProgress + Resolved), 9002 (none), 9003 (locked,
        // one InProgress) and a manager 9004. Hand count: 9001 → 2, 9002 → 0; 9003 and 9004 are not candidates.
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            INSERT INTO departments (Id, Code, Name) VALUES (9001, 'QA', 'Phòng kiểm thử');
            INSERT INTO employees (Id, Username, PasswordHash, Salt, FullName, Phone, Email, Role, DepartmentId, IsActive)
            VALUES (9001, 'qa1', 'h', 's', 'Kiểm Thử Một', '0999000011', 'qa1@test.example', 'Agent', 9001, 1),
                   (9002, 'qa2', 'h', 's', 'Kiểm Thử Hai', '0999000012', 'qa2@test.example', 'Agent', 9001, 1),
                   (9003, 'qa3', 'h', 's', 'Kiểm Thử Ba', '0999000013', 'qa3@test.example', 'Agent', 9001, 0),
                   (9004, 'qa4', 'h', 's', 'Kiểm Thử Bốn', '0999000014', 'qa4@test.example', 'Manager', 9001, 1);
            INSERT INTO tickets (Type, CustomerId, Title, Priority, State, AssignedAgentId, CreatedById, CreatedAt, DueAt,
                                 ResolvedAt, ResolutionNote)
            VALUES ('Complaint', 9001, 'Một', 'Medium', 'Open',       9001, 2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL),
                   ('Complaint', 9001, 'Hai', 'Medium', 'InProgress', 9001, 2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL),
                   ('Complaint', 9001, 'Ba',  'Medium', 'Resolved',   9001, 2, '2026-11-20 08:00:00', '2026-11-21 08:00:00',
                    '2026-11-20 10:00:00', 'Đã xử lý'),
                   ('Complaint', 9001, 'Bốn', 'Medium', 'InProgress', 9003, 2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL);
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketRepository repository = CustomerCareTestRows.NewTicketRepository(unitOfWork);

        // Act
        IReadOnlyDictionary<int, int> counts = repository.CountActiveTicketsByAgent("QA");

        // Assert
        Assert.Equal(new Dictionary<int, int> { [9001] = 2, [9002] = 0 }, counts);
    }
}
