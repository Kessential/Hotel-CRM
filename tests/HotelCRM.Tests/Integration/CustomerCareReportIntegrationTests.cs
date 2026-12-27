using HotelCRM.BLL.Queries;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Tests.Fakes;
using HotelCRM.Tests.Tickets;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// R2 and R1 of frm106 on a temporary database holding only the data set of <c>10-kiem-thu.md</c> 4.2 (no
/// <c>seed.sql</c>), with the real customer directory of TV2 for the current tiers. Expected values are the hand
/// table of 4.3, not the formula of the code. Now is 25/11/2026 12:00, the range 01/10/2026 – 30/11/2026.
/// </summary>
public class CustomerCareReportIntegrationTests
{
    private const int ManagerId = 1;
    private const int AnId = 2;
    private const int BinhId = 3;
    private const int CuongId = 4;
    private const int ReceptionistId = 5;

    private static readonly DateTime Now = new(2026, 11, 25, 12, 0, 0);
    private static readonly DateTime From = new(2026, 10, 1);
    private static readonly DateTime To = new(2026, 11, 30);

    // 10-kiem-thu.md 4.2: customers with their tier of today (KH5 rose to Gold after ticket 5), the two rooms, the
    // three agents holding the tickets, and the ten tickets with the deadlines fixed at creation.
    private const string DataSet = """
        INSERT INTO departments (Id, Code, Name) VALUES
            (1, 'GUEST', 'Quan hệ khách hàng'), (2, 'HOUSEKEEPING', 'Buồng phòng'), (3, 'MAINTENANCE', 'Kỹ thuật');
        INSERT INTO employees (Id, Username, PasswordHash, Salt, FullName, Phone, Email, Role, DepartmentId, IsActive) VALUES
            (1, 'quanly', 'x', 'x', 'Trần Thị Mai', '0901000002', 'mai@hotel.example', 'Manager', 1, 1),
            (2, 'an', 'x', 'x', 'Lê Văn An', '0901000004', 'an@hotel.example', 'Agent', 1, 1),
            (3, 'binh', 'x', 'x', 'Phạm Thị Bình', '0901000005', 'binh@hotel.example', 'Agent', 2, 1),
            (4, 'cuong', 'x', 'x', 'Đỗ Văn Cường', '0901000006', 'cuong@hotel.example', 'Agent', 3, 1),
            (5, 'letan', 'x', 'x', 'Ngô Thị Lan', '0901000003', 'letan@hotel.example', 'Receptionist', 1, 1);
        INSERT INTO customers (Id, FullName, Phone, Email, IdentityNumber, Nationality, Tier, CreatedAt) VALUES
            (1, 'Hà', '0910000001', 'ha@example.com', 'ID1', 'Việt Nam', 'Standard', '2026-01-01 08:00:00'),
            (2, 'Khoa', '0910000002', 'khoa@example.com', 'ID2', 'Việt Nam', 'Silver', '2026-01-01 08:00:00'),
            (3, 'Lan', '0910000003', 'lan@example.com', 'ID3', 'Việt Nam', 'Gold', '2026-01-01 08:00:00'),
            (4, 'Minh', '0910000004', 'minh@example.com', 'ID4', 'Việt Nam', 'VIP', '2026-01-01 08:00:00'),
            (5, 'Nga', '0910000005', 'nga@example.com', 'ID5', 'Việt Nam', 'Gold', '2026-01-01 08:00:00');
        INSERT INTO room_types (Id, Name, PricePerNight, Capacity) VALUES (1, 'Deluxe', 1500000, 2);
        INSERT INTO rooms (Id, Number, Floor, RoomTypeId) VALUES (1, '305', 3, 1), (2, '1203', 12, 1);
        INSERT INTO tickets (Id, Type, CustomerId, RoomId, Title, Priority, State, AssignedAgentId, CreatedById,
                             CreatedAt, DueAt, ResolvedAt, ResolutionNote, ClosedAt) VALUES
            (1, 'Complaint', 1, NULL, 'P1', 'Medium', 'Closed', 2, 1,
                '2026-10-05 09:00:00', '2026-10-06 09:00:00', '2026-10-06 09:00:00', 'x', '2026-10-07 09:00:00'),
            (2, 'ServiceRequest', 2, NULL, 'P2', 'Medium', 'Closed', 3, 1,
                '2026-10-12 14:00:00', '2026-10-12 21:12:00', '2026-10-12 21:13:00', 'x', '2026-10-13 09:00:00'),
            (3, 'Maintenance', 3, 2, 'P3', 'Urgent', 'Closed', 4, 1,
                '2026-10-20 22:00:00', '2026-10-21 00:15:00', '2026-10-20 23:50:00', 'x', '2026-10-21 09:00:00'),
            (4, 'Complaint', 4, NULL, 'P4', 'High', 'Closed', 2, 1,
                '2026-10-31 20:00:00', '2026-11-01 02:00:00', '2026-11-01 03:00:00', 'x', '2026-11-02 09:00:00'),
            (5, 'Complaint', 5, NULL, 'P5', 'Medium', 'Closed', 2, 1,
                '2026-11-03 08:00:00', '2026-11-04 05:36:00', '2026-11-04 05:00:00', 'x', '2026-11-05 09:00:00'),
            (6, 'ServiceRequest', 1, NULL, 'P6', 'Low', 'InProgress', 3, 1,
                '2026-11-10 08:00:00', '2026-11-11 00:00:00', '2026-11-10 15:00:00', 'x', NULL),
            (7, 'Maintenance', 2, 1, 'P7', 'Urgent', 'InProgress', 4, 1,
                '2026-11-18 07:00:00', '2026-11-18 09:42:00', NULL, NULL, NULL),
            (8, 'Complaint', 3, NULL, 'P8', 'High', 'Open', NULL, 1,
                '2026-11-25 08:00:00', '2026-11-25 17:00:00', NULL, NULL, NULL),
            (9, 'ServiceRequest', 4, NULL, 'P9', 'Urgent', 'Resolved', 3, 1,
                '2026-11-22 10:00:00', '2026-11-22 11:00:00', '2026-11-22 10:40:00', 'x', NULL),
            (10, 'Complaint', 2, NULL, 'P10', 'Medium', 'Closed', 2, 1,
                '2026-09-30 23:30:00', '2026-10-01 21:06:00', '2026-10-02 08:00:00', 'x', '2026-10-03 09:00:00');
        """;

    [Fact]
    [Trait("TC", "TC1-13")]
    public void GetTicketSla_HandDataSet_MatchesHandTableCellByCell()
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        TicketSlaReport report = NewService(unitOfWork).GetTicketSla(Account(unitOfWork, ManagerId), From, To);

        // Assert: 4.3, columns on-time / late / open on time / open overdue, then tickets, late, rate.
        Assert.Equal(
            [
                new SlaGroupRow("Khiếu nại", 2, 1, 1, 0),
                new SlaGroupRow("Yêu cầu dịch vụ", 1, 1, 0, 1),
                new SlaGroupRow("Sửa chữa", 1, 0, 0, 1),
            ],
            report.ByType);
        // 10/2026: 1, 3 on time; 2, 4 late. 11/2026: 5, 9 on time; 8 open on time; 6, 7 open past the deadline.
        Assert.Equal([new SlaGroupRow("10/2026", 2, 2, 0, 0), new SlaGroupRow("11/2026", 2, 0, 1, 2)], report.ByMonth);
        Assert.Equal(
            [
                new SlaGroupRow("Standard", 1, 0, 0, 1),
                new SlaGroupRow("Silver", 0, 1, 0, 1),
                new SlaGroupRow("Gold", 2, 0, 1, 0),
                new SlaGroupRow("VIP", 1, 1, 0, 0),
            ],
            report.ByTier);
        Assert.Equal(new SlaGroupRow("Tổng", 4, 2, 1, 2), report.Total);
        Assert.Equal(9, report.Total.TicketCount);
        Assert.Equal(4, report.Total.LateCount);
        Assert.Equal(0.444m, Math.Round(report.Total.LateRate, 3));
        Assert.Equal([(4, 2), (5, 2)], report.ByMonth.Select(row => (row.TicketCount, row.LateCount)));
        Assert.Equal([0.25m, 0.667m, 0.5m], report.ByType.Select(row => Math.Round(row.LateRate, 3)));
        Assert.Equal([0.5m, 1m, 0m, 0.5m], report.ByTier.Select(row => row.LateRate));
    }

    [Fact]
    public void GetAgentPerformance_HandDataSet_CountsTheTicketsOfTheRangeHeldByEachAgent()
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<AgentPerformanceRow> rows =
            NewService(unitOfWork).GetAgentPerformance(Account(unitOfWork, ManagerId), From, To);

        // Assert, by department name (Buồng phòng, Kỹ thuật, Quan hệ khách hàng). Ticket 10 is out of the range.
        // Bình: tickets 2, 6, 9; 2 and 9 resolved after 7 h 13 min and 40 min → (7,2167 + 0,6667) / 2 = 3,94 h
        // (6 is reopened, so not resolved); late: 2 (resolved late), 6 (open past its deadline).
        // Cường: 3, 7; 3 resolved after 1 h 50 min = 1,83 h; late: 7.
        // An: 1, 4, 5, all resolved, after 24 h, 7 h, 21 h → 52 / 3 = 17,33 h; late: 4.
        Assert.Equal([BinhId, CuongId, AnId], rows.Select(row => row.AgentId));
        Assert.Equal(
            [(3, 2, 2), (2, 1, 1), (3, 3, 1)],
            rows.Select(row => (row.AssignedCount, row.ResolvedCount, row.LateCount)));
        Assert.Equal([3.94m, 1.83m, 17.33m], rows.Select(row => Math.Round(row.AverageHours!.Value, 2)));
    }

    [Fact]
    public void GetTicketSla_Receptionist_IsRefused()
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        Employee receptionist = Account(unitOfWork, ReceptionistId);

        // Act + Assert
        var error = Assert.Throws<AuthorizationException>(
            () => NewService(unitOfWork).GetTicketSla(receptionist, From, To));
        Assert.Equal("Bạn không có quyền xem báo cáo.", error.Message);
    }

    // TierOrder of CustomerCareReportService copies the tier names of the customer subsystem, since only the name
    // crosses the boundary. The hand data set has a customer in every tier, so R2 by tier must list exactly the
    // tier ladder of MembershipTier, lowest first; renaming or adding a tier there makes this fail.
    [Fact]
    public void GetTicketSla_EveryTierPresent_ByTierFollowsTheMembershipTierLadder()
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var ladder = new List<string>();
        for (MembershipTier? tier = new StandardTier(); tier is not null; tier = tier.Next())
        {
            ladder.Add(tier.Name);
        }

        // Act
        TicketSlaReport report = NewService(unitOfWork).GetTicketSla(Account(unitOfWork, ManagerId), From, To);

        // Assert
        Assert.Equal(ladder, report.ByTier.Select(row => row.Label));
    }

    [Fact]
    public void Reports_MaximumEndDate_IncludesAllTicketsInRange()
    {
        using var database = NewDatabase();
        using UnitOfWork work = database.CreateUnitOfWork();
        var query = new CustomerCareReportQuery(work);

        Assert.Equal(query.GetSlaCounts(From, To, Now), query.GetSlaCounts(From, DateTime.MaxValue, Now));
        Assert.Equal(query.GetAgentPerformance(From, To, Now),
            query.GetAgentPerformance(From, DateTime.MaxValue, Now));
    }

    private static TestDatabase NewDatabase()
    {
        var database = new TestDatabase(TestDatabase.ScriptPath("schema.sql"));
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = DataSet;
        command.ExecuteNonQuery();
        return database;
    }

    private static CustomerCareReportService NewService(UnitOfWork unitOfWork)
    {
        return new CustomerCareReportService(
            new CustomerCareReportQuery(unitOfWork),
            new CustomerDirectory(new CustomerRepository(unitOfWork)),
            TicketTestData.Factories().Values.ToList(),
            new FixedClock(Now));
    }

    private static Employee Account(UnitOfWork unitOfWork, int employeeId)
    {
        return new EmployeeRepository(unitOfWork).FindById(employeeId)!;
    }
}
