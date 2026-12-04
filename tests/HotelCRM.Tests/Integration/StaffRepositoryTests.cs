using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// The writes and the frm101 queries of <see cref="EmployeeRepository"/>, <see cref="DepartmentRepository"/> and
/// <see cref="TicketRepository.GetActiveByDepartment"/> on a temporary database with the seed (P3-M8). Seed
/// staff: 1 admin, 2 quanly, 3 letan, 4 an (department 1, GUEST); 5 binh (department 2, HOUSE); P3-M7 agents:
/// 6 cuong (department 3, ENG), 7 dung (1), 8 hanh (2), 9 khoa (3). Tests that count tickets remove the
/// customer care rows of the seed first, which also locks 6-9.
/// Short checks, not one of the four integration cases of PLAN 5.8.
/// </summary>
public class StaffRepositoryTests
{
    [Fact]
    public void GetWorkloads_TicketsInEveryState_CountsOnlyOpenAndInProgressPerEmployee()
    {
        // Arrange: An holds 9001 (Open) and 9002 (InProgress) and resolved 9003; Bình, locked, holds 9004
        // (InProgress); 9005 is Open and unassigned. Hand count: An 2, Bình 1, everybody else 0 (6-9 locked).
        using var database = new TestDatabase();
        InsertTickets(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<StaffWorkload> workloads = new EmployeeRepository(unitOfWork).GetWorkloads();

        // Assert: one row per employee, not one per ticket.
        Assert.Equal(
            new[]
            {
                new StaffWorkload(1, 1, true, 0),
                new StaffWorkload(2, 1, true, 0),
                new StaffWorkload(3, 1, true, 0),
                new StaffWorkload(4, 1, true, 2),
                new StaffWorkload(5, 2, false, 1),
                new StaffWorkload(6, 3, false, 0),
                new StaffWorkload(7, 1, false, 0),
                new StaffWorkload(8, 2, false, 0),
                new StaffWorkload(9, 3, false, 0),
            },
            workloads);
    }

    [Fact]
    public void GetActiveByDepartment_TicketsInEveryState_ReturnsActiveTicketsOfItsStaffByDeadline()
    {
        // Arrange
        using var database = new TestDatabase();
        InsertTickets(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketRepository tickets = CustomerCareTestRows.NewTicketRepository(unitOfWork);
        int front = new DepartmentRepository(unitOfWork).Add(new Department(0, "FRONT", "Tiền sảnh"));

        // Act
        IReadOnlyList<SupportTicket> guest = tickets.GetActiveByDepartment(1);
        IReadOnlyList<SupportTicket> house = tickets.GetActiveByDepartment(2);
        IReadOnlyList<SupportTicket> empty = tickets.GetActiveByDepartment(front);

        // Assert: 9002 is due 20/11 17:00, before 9001 (21/11 08:00); the resolved and unassigned ones are left out;
        // the locked Bình still holds 9004.
        Assert.Equal(new[] { 9002, 9001 }, guest.Select(t => t.Id));
        Assert.Equal(new[] { 9004 }, house.Select(t => t.Id));
        Assert.IsType<ServiceRequestTicket>(house[0]);
        Assert.Empty(empty);
    }

    [Fact]
    public void AddThenUpdate_Employee_ReadsBackEveryColumn()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var employees = new EmployeeRepository(unitOfWork);
        var house = new Department(2, "HOUSE", "Buồng phòng");
        var guest = new Department(1, "GUEST", "Quan hệ khách hàng");

        // Act: add an agent, then make her a locked manager of GUEST with a new password.
        int id = employees.Add(new Agent(0, "Lê Thị Mai", "0901000099", "mai.lt@hotel.example", "mai.lt", "hash1", "salt1", house));
        Employee manager = new Manager(id, "Lê Thị Mai", "0901000098", "mai@hotel.example", "mai.lt", "hash1", "salt1", guest);
        manager.SetActive(false, actorId: 1);
        manager.ChangePassword(true, "Matkhau@2", "hash2", "salt2");
        employees.Update(manager);
        Employee? saved = employees.FindByUsername("MAI.LT");

        // Assert: Id 10 follows the nine seed employees.
        Assert.Equal(10, id);
        Assert.NotNull(saved);
        Assert.IsType<Manager>(saved);
        Assert.Equal(id, saved.Id);
        Assert.Equal("0901000098", saved.Phone);
        Assert.Equal("mai@hotel.example", saved.Email);
        Assert.Equal(1, saved.Department.Id);
        Assert.False(saved.IsActive);
        Assert.Equal("hash2", saved.PasswordHash);
        Assert.Equal("salt2", saved.Salt);
        Assert.Equal(new[] { 1, 2, 3, 4, 7, 10 }, employees.GetByDepartment(1).Select(e => e.Id));
    }

    [Fact]
    public void AddThenUpdate_Department_FindsByCodeAndNewName()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var departments = new DepartmentRepository(unitOfWork);

        // Act
        int id = departments.Add(new Department(0, "front", "Tiền sảnh"));
        Department added = departments.FindById(id)!;
        added.Rename("Sảnh đón");
        departments.Update(added);

        // Assert: Id 4 follows the three seed departments; the code was stored in upper case.
        Assert.Equal(4, id);
        Assert.Equal(id, departments.FindByCode("FRONT")?.Id);
        Assert.Equal(id, departments.FindByName("Sảnh đón")?.Id);
        Assert.Null(departments.FindByName("Tiền sảnh"));
        Assert.Equal(new[] { "GUEST", "HOUSE", "ENG", "FRONT" }, departments.GetAll().Select(d => d.Code));
    }

    private static void InsertTickets(TestDatabase database)
    {
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            UPDATE employees SET IsActive = 0 WHERE Id = 5;
            INSERT INTO tickets (Id, Type, CustomerId, Title, Priority, State, AssignedAgentId, CreatedById,
                                 CreatedAt, DueAt, ResolvedAt, ResolutionNote)
            VALUES (9001, 'Complaint', 9001, 'Mới', 'Medium', 'Open', 4, 2,
                    '2026-11-20 08:00:00', '2026-11-21 08:00:00', NULL, NULL),
                   (9002, 'Complaint', 9001, 'Đang xử lý', 'High', 'InProgress', 4, 2,
                    '2026-11-20 08:00:00', '2026-11-20 17:00:00', NULL, NULL),
                   (9003, 'Complaint', 9001, 'Đã giải quyết', 'High', 'Resolved', 4, 2,
                    '2026-11-20 08:00:00', '2026-11-20 17:00:00', '2026-11-20 10:00:00', 'Xong'),
                   (9004, 'ServiceRequest', 9001, 'Thêm khăn', 'Medium', 'InProgress', 5, 2,
                    '2026-11-20 08:00:00', '2026-11-20 16:00:00', NULL, NULL),
                   (9005, 'Complaint', 9001, 'Chưa giao', 'Low', 'Open', NULL, 2,
                    '2026-11-20 08:00:00', '2026-11-22 08:00:00', NULL, NULL);
            """);
    }
}
