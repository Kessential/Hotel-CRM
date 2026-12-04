using HotelCRM.BLL.Factories;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Tests.Tickets;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Rows and helpers for the integration tests of the customer care repositories (TV1). Tickets and surveys
/// need a customer, a room and checked-out bookings to point to (foreign keys into TV2's tables); until the
/// TV2 block of <c>seed.sql</c> has them (P3-M7, question 7.9), the tests insert their own with plain SQL.
/// Ids start at 9001 so that they never meet the Ids of the seed.
/// </summary>
internal static class CustomerCareTestRows
{
    public const int CustomerId = 9001;
    public const int RoomId = 9001;
    public const int BookingId = 9001;
    public const int SecondBookingId = 9002;

    /// <summary>
    /// Inserts one customer, one room and two checked-out bookings of that customer in that room, made by the
    /// seed employee <c>admin</c> (Id 1).
    /// </summary>
    public static void InsertCustomerStays(TestDatabase database)
    {
        Run(database, """
            INSERT INTO room_types (Id, Name, PricePerNight, Capacity) VALUES (9001, 'Phòng kiểm thử', 1000000, 2);
            INSERT INTO rooms (Id, Number, Floor, RoomTypeId) VALUES (9001, '9901', 9, 9001);
            INSERT INTO customers (Id, FullName, Phone, Email, IdentityNumber, Nationality, CreatedAt)
                VALUES (9001, 'Khách Kiểm Thử', '0999000001', 'kiemthu@test.example', '999999999999', 'Việt Nam',
                        '2026-11-01 08:00:00');
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status,
                                  CreatedById, CreatedAt, CheckedInAt, CheckedOutAt)
                VALUES (9001, 9001, 9001, '2026-11-10', '2026-11-12', 1000000, 'CheckedOut',
                        1, '2026-11-01 08:00:00', '2026-11-10 14:00:00', '2026-11-12 11:00:00'),
                       (9002, 9001, 9001, '2026-11-15', '2026-11-16', 1000000, 'CheckedOut',
                        1, '2026-11-01 08:00:00', '2026-11-15 14:00:00', '2026-11-16 11:00:00');
            """);
    }

    /// <summary>
    /// Adds customers 9002-9005 and six tickets (agent An, Id 4) to the rows of <see cref="InsertCustomerStays"/>,
    /// for the tests of the classes the customer subsystem asks about tickets:
    /// 9001 has a Resolved complaint (01/11) and a Closed repair (05/11); 9002 a Closed complaint and an Open
    /// service request; 9003 an Open complaint; 9004 nothing; 9005 only a Closed service request.
    /// </summary>
    public static void InsertCustomerTickets(TestDatabase database)
    {
        Run(database, """
            INSERT INTO customers (Id, FullName, Phone, Email, IdentityNumber, Nationality, CreatedAt)
                VALUES (9002, 'Khách Thứ Hai', '0999000002', 'hai@test.example', '999999999902', 'Việt Nam',
                        '2026-11-01 08:00:00'),
                       (9003, 'Khách Thứ Ba', '0999000003', 'ba@test.example', '999999999903', 'Việt Nam',
                        '2026-11-01 08:00:00'),
                       (9004, 'Khách Thứ Tư', '0999000004', 'tu@test.example', '999999999904', 'Việt Nam',
                        '2026-11-01 08:00:00'),
                       (9005, 'Khách Thứ Năm', '0999000005', 'nam@test.example', '999999999905', 'Việt Nam',
                        '2026-11-01 08:00:00');
            INSERT INTO tickets (Id, Type, CustomerId, RoomId, Title, Description, Priority, State, AssignedAgentId,
                                 CreatedById, CreatedAt, DueAt, ResolvedAt, ResolutionNote, ClosedAt)
                VALUES (9001, 'Complaint', 9001, NULL, 'Phòng ồn', 'Nhạc to.', 'High', 'Resolved', 4,
                        1, '2026-11-01 09:00:00', '2026-11-01 18:00:00', '2026-11-01 11:00:00', 'Đã đổi phòng', NULL),
                       (9002, 'Maintenance', 9001, 9001, 'Hỏng vòi sen', '', 'Medium', 'Closed', 4,
                        1, '2026-11-05 09:00:00', '2026-11-05 21:00:00', '2026-11-05 10:00:00', 'Đã thay vòi',
                        '2026-11-05 15:00:00'),
                       (9003, 'Complaint', 9002, NULL, 'Chờ lâu', 'Chờ nhận phòng một giờ.', 'Medium', 'Closed', 4,
                        1, '2026-11-02 09:00:00', '2026-11-03 09:00:00', '2026-11-02 10:00:00', 'Đã xin lỗi khách',
                        '2026-11-02 12:00:00'),
                       (9004, 'ServiceRequest', 9002, NULL, 'Thêm khăn', '', 'Low', 'Open', NULL,
                        1, '2026-11-06 09:00:00', '2026-11-06 17:00:00', NULL, NULL, NULL),
                       (9005, 'Complaint', 9003, NULL, 'Phòng bẩn', 'Sàn chưa lau.', 'Medium', 'Open', NULL,
                        1, '2026-11-07 09:00:00', '2026-11-08 09:00:00', NULL, NULL, NULL),
                       (9006, 'ServiceRequest', 9005, NULL, 'Gọi taxi', '', 'Low', 'Closed', 4,
                        1, '2026-11-08 09:00:00', '2026-11-08 17:00:00', '2026-11-08 09:30:00', 'Đã gọi xe',
                        '2026-11-08 10:00:00');
            """);
    }

    /// <summary>
    /// A unit of work on a database file that does not exist: any query fails to open it, so a call that returns
    /// on it ran no query.
    /// </summary>
    public static UnitOfWork NewUnitOfWorkWithoutDatabase()
    {
        string path = Path.Combine(Path.GetTempPath(), $"hotelcrm-missing-{Guid.NewGuid():N}.db");
        return new UnitOfWork($"Data Source={path};Mode=ReadWrite;Pooling=False");
    }

    /// <summary>
    /// Takes the customer care rows of the seed (P3-M7) out of the way, for a test whose hand count covers a whole
    /// table (every ticket, every log line, every agent of a department). Deletes in foreign key order: the rows
    /// TV2 writes for a closed ticket (goodwill points, system interactions) first, then surveys, logs and
    /// tickets. The P3 agents (Id 6-9) are locked rather than deleted, because TV2's rows may point to them;
    /// what stays is the P2 seed: An in Guest Relations, Bình in Housekeeping, nobody in Engineering.
    /// </summary>
    public static void RemoveCustomerCareSeed(TestDatabase database)
    {
        Run(database, """
            DELETE FROM point_transactions WHERE TicketId IS NOT NULL;
            DELETE FROM interactions WHERE TicketId IS NOT NULL;
            DELETE FROM survey_answers;
            DELETE FROM surveys;
            DELETE FROM ticket_logs;
            DELETE FROM tickets;
            UPDATE employees SET IsActive = 0 WHERE Id BETWEEN 6 AND 9;
            """);
    }

    /// <summary>A ticket repository that rebuilds tickets through the factory table, as Program.cs wires it.</summary>
    public static TicketRepository NewTicketRepository(UnitOfWork unitOfWork)
    {
        IReadOnlyDictionary<string, TicketFactory> factories = TicketTestData.Factories();
        return new TicketRepository(unitOfWork, (type, snapshot) => TicketFactory.Find(factories, type).Restore(snapshot));
    }

    /// <summary>Runs SQL on a connection of its own, outside any unit of work (setup of a test).</summary>
    public static void Run(TestDatabase database, string sql)
    {
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON; " + sql;
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Reads one number on a connection of its own. Inside a unit of work it shows what other requests
    /// see: only committed rows.
    /// </summary>
    public static long Scalar(TestDatabase database, string sql)
    {
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }
}
