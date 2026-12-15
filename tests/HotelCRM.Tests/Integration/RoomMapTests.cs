using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Hotel;
using HotelCRM.Tests.Fakes;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks the room map (frm202, <see cref="StayService.GetRoomMap"/>) on the seeded temporary database with the
/// clock at 07/12/2026. Expected rows are counted by hand from seed.sql: 50 rooms; checked-in bookings 58 (room 503),
/// 59 (302), 62 (201), 63 (401), 64 (402); reserved bookings 60 (501, from 20/12), 61 (202, from 18/12), 65 (304,
/// from 02/01/2027), 66 (403, from 28/12), 67 (306, from 24/12). Not one of the four integration cases of PLAN 5.8.
/// </summary>
public class RoomMapTests
{
    private static readonly DateTime Today = new(2026, 12, 7);

    [Fact]
    public void GetRoomMap_Seed_FiftyRoomsByFloorThenNumberWithFiveInHouseAndFiveReserved()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<RoomMapRow> map = new RoomRepository(unitOfWork).GetRoomMap(Today);

        // Assert
        Assert.Equal(50, map.Count);
        Assert.Equal("101", map[0].Number);
        Assert.Equal("605", map[^1].Number);
        Assert.Equal([1, 2, 3, 4, 5, 6], map.Select(room => room.Floor).Distinct());
        Assert.Equal(["201", "302", "401", "402", "503"], map.Where(room => room.State == RoomState.Occupied).Select(room => room.Number).Order());
        Assert.Equal(["202", "304", "306", "403", "501"], map.Where(room => room.State == RoomState.Reserved).Select(room => room.Number).Order());
        Assert.Equal(40, map.Count(room => room.State == RoomState.Free));
    }

    [Fact]
    public void GetRoomMap_OccupiedAndReservedRooms_CarryGuestAndDates()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<RoomMapRow> map = new RoomRepository(unitOfWork).GetRoomMap(Today);

        // Assert: room 503 holds booking 58 of Kim Min-jun until today; 304 holds booking 65, arriving in 2027.
        RoomMapRow occupied = map.Single(room => room.Number == "503");
        Assert.Equal("Kim Min-jun", occupied.CustomerName);
        Assert.Equal(new DateTime(2026, 12, 7), occupied.CheckOutDate);
        RoomMapRow reserved = map.Single(room => room.Number == "304");
        Assert.Equal(new DateTime(2027, 1, 2), reserved.CheckInDate);
        Assert.Equal("Deluxe đôi", reserved.RoomTypeName);
        RoomMapRow free = map.Single(room => room.Number == "305");
        Assert.Null(free.CustomerName);
        Assert.Null(free.CheckInDate);
    }

    [Fact]
    public void GetRoomMap_RoomWithAStayAndALaterReservation_ShowsTheStay()
    {
        // Arrange: a reservation after the stay in room 503 (booking 58); the checked-in booking must win.
        using var database = new TestDatabase();
        Run(database, """
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status,
                                  CreatedById, CreatedAt) VALUES
                (900, 1, 20, '2026-12-09', '2026-12-12', 5000000, 'Reserved', 3, '2026-12-01 08:00:00');
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        RoomMapRow room = new RoomRepository(unitOfWork).GetRoomMap(Today).Single(row => row.Number == "503");

        // Assert
        Assert.Equal(RoomState.Occupied, room.State);
        Assert.Equal("Kim Min-jun", room.CustomerName);
    }

    [Fact]
    public void GetRoomMap_ReservationThatStartedBeforeToday_IsNotCounted()
    {
        // Arrange: a reserved booking whose guest never came (check-in 05/12) must not hold room 305.
        using var database = new TestDatabase();
        Run(database, """
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status,
                                  CreatedById, CreatedAt) VALUES
                (900, 1, 11, '2026-12-05', '2026-12-06', 1250000, 'Reserved', 3, '2026-12-01 08:00:00');
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        RoomMapRow room = new RoomRepository(unitOfWork).GetRoomMap(Today).Single(row => row.Number == "305");

        // Assert
        Assert.Equal(RoomState.Free, room.State);
    }

    [Fact]
    public void GetRoomMap_LateGuestWithNightsLeft_StaysReserved()
    {
        // Arrange: booking 05/12 to 09/12, not checked in yet on 07/12; room 305 is still held for this guest.
        using var database = new TestDatabase();
        Run(database, """
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status,
                                  CreatedById, CreatedAt) VALUES
                (900, 1, 11, '2026-12-05', '2026-12-09', 1250000, 'Reserved', 3, '2026-12-01 08:00:00');
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        RoomMapRow room = new RoomRepository(unitOfWork).GetRoomMap(Today).Single(row => row.Number == "305");

        // Assert
        Assert.Equal(RoomState.Reserved, room.State);
        Assert.Equal(new DateTime(2026, 12, 5), room.CheckInDate);
    }

    [Fact]
    public void GetRoomMap_Service_UsesTheDayOfTheClock()
    {
        // Arrange: on 21/12 booking 60 (room 501, 20/12 to 23/12) has nights left; booking 61 (room 202) ends today.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var service = new StayService(
            new RoomRepository(unitOfWork),
            new BookingRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            new PointTransactionRepository(unitOfWork),
            new InteractionRepository(unitOfWork),
            new FakeSurveyScheduler(),
            unitOfWork,
            new FixedClock(new DateTime(2026, 12, 21, 9, 0, 0)));

        // Act
        IReadOnlyList<RoomMapRow> map = service.GetRoomMap();

        // Assert: 202 (18/12 to 21/12) has no night left and drops out; 501 still holds although the guest is late.
        Assert.Equal(RoomState.Reserved, map.Single(room => room.Number == "501").State);
        Assert.Equal(RoomState.Free, map.Single(room => room.Number == "202").State);
    }

    [Fact]
    public void GetRoomMap_Seed_CarriesTheBookingAndMarksTheOverdueGuests()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<RoomMapRow> map = new RoomRepository(unitOfWork).GetRoomMap(Today);

        // Assert: 503 holds booking 58, 304 booking 65, 305 none. On 07/12 the guests of 402 (out 04/12), 302 (05/12),
        // 201 and 401 (06/12) are overdue; 503 leaves today, so it is not.
        Assert.Equal(58, map.Single(room => room.Number == "503").BookingId);
        Assert.Equal(65, map.Single(room => room.Number == "304").BookingId);
        Assert.Null(map.Single(room => room.Number == "305").BookingId);
        Assert.Equal(["201", "302", "401", "402"], map.Where(room => room.IsOverdue(Today)).Select(room => room.Number).Order());
    }

    private static void Run(TestDatabase database, string sql)
    {
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
