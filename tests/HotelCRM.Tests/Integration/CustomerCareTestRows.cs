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
