using HotelCRM.BLL.Services;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Tests.Tickets;
using static HotelCRM.Tests.Integration.TicketServiceTestSetup;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// TC1-14 (Q6, Q2): the service itself refuses, whatever the page shows. An (seed Id 4) holds 4 active
/// tickets (9101–9104, of which 9101 is Open) and 3 Resolved ones (9105–9107); 9108 and 9109 are Open and
/// unassigned.
/// </summary>
public class TicketRbacIntegrationTests
{
    private const int AnsOpenTicket = 9101;
    private const int AnsResolvedTicket = 9105;
    private const int UnassignedTicket = 9108;
    private const int SecondUnassignedTicket = 9109;

    [Fact]
    [Trait("TC", "TC1-14")]
    public void AssignManually_ByReceptionist_ThrowsAuthorizationAndChangesNothing()
    {
        // Arrange
        using TestDatabase database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketService service = NewService(unitOfWork);

        // Act
        var exception = Assert.Throws<AuthorizationException>(() => service.AssignManually(
            Account(unitOfWork, ReceptionistId), UnassignedTicket, TicketTestData.AnId));

        // Assert
        Assert.Equal("Bạn không có quyền phân công phiếu yêu cầu.", exception.Message);
        AssertUnchanged(database, UnassignedTicket, "State = 'Open' AND AssignedAgentId IS NULL");
    }

    [Fact]
    [Trait("TC", "TC1-14")]
    public void Start_ByAnotherAgent_ThrowsAuthorizationAndChangesNothing()
    {
        // Arrange
        using TestDatabase database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketService service = NewService(unitOfWork);

        // Act
        var exception = Assert.Throws<AuthorizationException>(
            () => service.Start(Account(unitOfWork, TicketTestData.BinhId), AnsOpenTicket));

        // Assert
        Assert.Equal("Chỉ nhân viên được giao mới bắt đầu, giải quyết được phiếu yêu cầu này.", exception.Message);
        AssertUnchanged(database, AnsOpenTicket, "State = 'Open' AND AssignedAgentId = 4");
    }

    [Fact]
    [Trait("TC", "TC1-14")]
    public void Close_ByAgent_ThrowsAuthorizationAndChangesNothing()
    {
        // Arrange
        using TestDatabase database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketService service = NewService(unitOfWork);

        // Act
        var exception = Assert.Throws<AuthorizationException>(
            () => service.Close(Account(unitOfWork, TicketTestData.AnId), AnsResolvedTicket));

        // Assert
        Assert.Equal("Bạn không có quyền đóng phiếu yêu cầu.", exception.Message);
        AssertUnchanged(database, AnsResolvedTicket, "State = 'Resolved' AND ClosedAt IS NULL");
    }

    [Fact]
    [Trait("TC", "TC1-14")]
    public void AssignManuallyAndStart_ByAdministrator_SucceedAndLogTheAdministrator()
    {
        // Arrange
        using TestDatabase database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketService service = NewService(unitOfWork);

        // Act: the two operations refused above.
        service.AssignManually(Account(unitOfWork, AdminId), UnassignedTicket, TicketTestData.AnId);
        service.Start(Account(unitOfWork, AdminId), AnsOpenTicket);

        // Assert: An now holds 5 active tickets (the 3 Resolved ones do not count, Q2).
        Assert.Equal(5, CustomerCareTestRows.Scalar(database,
            "SELECT COUNT(*) FROM tickets WHERE AssignedAgentId = 4 AND State IN ('Open', 'InProgress');"));
        Assert.Equal(1, CustomerCareTestRows.Scalar(database,
            "SELECT COUNT(*) FROM tickets WHERE Id = 9101 AND State = 'InProgress' AND AssignedAgentId = 4;"));
        Assert.Equal(2, CustomerCareTestRows.Scalar(database, "SELECT COUNT(*) FROM ticket_logs;"));
        Assert.Equal(1, CustomerCareTestRows.Scalar(database, """
            SELECT COUNT(*) FROM ticket_logs
            WHERE TicketId = 9108 AND EmployeeId = 1 AND Action = 'Assign' AND FromState = 'Open' AND ToState = 'Open'
              AND Note = 'Giao cho Nguyễn Văn An.' AND At = '2026-11-22 09:00:00';
            """));
        Assert.Equal(1, CustomerCareTestRows.Scalar(database, """
            SELECT COUNT(*) FROM ticket_logs
            WHERE TicketId = 9101 AND EmployeeId = 1 AND Action = 'Start' AND FromState = 'Open'
              AND ToState = 'InProgress' AND At = '2026-11-22 09:00:00';
            """));
    }

    [Fact]
    [Trait("TC", "TC1-14")]
    public void Start_ByAdministratorOnUnassignedTicket_PassesPermissionAndIsRefusedByTheRule()
    {
        // Arrange
        using TestDatabase database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketService service = NewService(unitOfWork);

        // Act
        var exception = Assert.Throws<BusinessRuleException>(
            () => service.Start(Account(unitOfWork, AdminId), SecondUnassignedTicket));

        // Assert
        Assert.Equal("Phiếu yêu cầu 9109 chưa được phân công, không thể bắt đầu xử lý.", exception.Message);
        AssertUnchanged(database, SecondUnassignedTicket, "State = 'Open' AND AssignedAgentId IS NULL");
    }

    private static TestDatabase NewDatabase()
    {
        var database = new TestDatabase();
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            INSERT INTO tickets (Id, Type, CustomerId, Title, Priority, State, AssignedAgentId, CreatedById,
                                 CreatedAt, DueAt, ResolvedAt, ResolutionNote)
            VALUES (9101, 'Complaint', 9001, 'Một',  'Medium', 'Open',       4,    2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL),
                   (9102, 'Complaint', 9001, 'Hai',  'Medium', 'InProgress', 4,    2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL),
                   (9103, 'Complaint', 9001, 'Ba',   'Medium', 'InProgress', 4,    2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL),
                   (9104, 'Complaint', 9001, 'Bốn',  'Medium', 'Open',       4,    2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL),
                   (9105, 'Complaint', 9001, 'Năm',  'Medium', 'Resolved',   4,    2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', '2026-11-20 10:00:00', 'Đã xử lý'),
                   (9106, 'Complaint', 9001, 'Sáu',  'Medium', 'Resolved',   4,    2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', '2026-11-20 10:00:00', 'Đã xử lý'),
                   (9107, 'Complaint', 9001, 'Bảy',  'Medium', 'Resolved',   4,    2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', '2026-11-20 10:00:00', 'Đã xử lý'),
                   (9108, 'Complaint', 9001, 'Tám',  'Medium', 'Open',       NULL, 2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL),
                   (9109, 'Complaint', 9001, 'Chín', 'Medium', 'Open',       NULL, 2, '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL);
            """);
        return database;
    }

    private static void AssertUnchanged(TestDatabase database, int ticketId, string originalValues)
    {
        Assert.Equal(1, CustomerCareTestRows.Scalar(
            database, $"SELECT COUNT(*) FROM tickets WHERE Id = {ticketId} AND {originalValues};"));
        Assert.Equal(0, CustomerCareTestRows.Scalar(database, "SELECT COUNT(*) FROM ticket_logs;"));
    }
}
