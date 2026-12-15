using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="RoomRepository"/> and <see cref="BookingRepository"/> on the seeded temporary database
/// (P3, TV2); not one of the four integration cases of PLAN 5.8. Expected values come from seed.sql.
/// </summary>
public class HotelRepositoryTests
{
    [Fact]
    public void FindById_SuiteRoom_ComesWithItsRoomType()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);

        // Act
        Room? room = repository.FindById(20);

        // Assert
        Assert.NotNull(room);
        Assert.Equal("503", room.Number);
        Assert.Equal(5, room.Floor);
        Assert.Equal("Suite", room.RoomType.Name);
        Assert.Equal(5_000_000m, room.RoomType.PricePerNight);
    }

    [Fact]
    public void FindByIds_RoomsOfTwoTypes_OrderedByNumberAndRoomsOfOneTypeShareIt()
    {
        // Arrange: rooms 13 (401) and 14 (402) are both "Gia đình"; 99 does not exist. In the seed, Id order
        // and number order are the same, so a room with a higher Id and a lower number is added: sorting by
        // Id would put it last.
        using var database = new TestDatabase();
        AddRoom(database, id: 900, number: "100", floor: 1, roomTypeId: 1);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);

        // Act
        IReadOnlyList<Room> rooms = repository.FindByIds([14, 99, 900, 13]);

        // Assert
        Assert.Equal(["100", "401", "402"], rooms.Select(room => room.Number));
        Assert.Equal("Tiêu chuẩn", rooms[0].RoomType.Name);
        Assert.Same(rooms[1].RoomType, rooms[2].RoomType);
    }

    [Fact]
    public void FindCheckedInRooms_GuestStayingNow_ReturnsTheRoom()
    {
        // Arrange: booking 58 of customer 2 is checked in, room 503.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);

        // Act
        IReadOnlyList<Room> rooms = repository.FindCheckedInRooms(2);

        // Assert
        Assert.Equal(["503"], rooms.Select(room => room.Number));
    }

    [Fact]
    public void FindCheckedInRooms_GuestWithOnlyPastStays_ReturnsEmpty()
    {
        // Arrange: customer 1 has checked-out bookings only.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);

        // Act
        IReadOnlyList<Room> rooms = repository.FindCheckedInRooms(1);

        // Assert
        Assert.Empty(rooms);
    }

    [Fact]
    public void GetStaySummaries_KnownAndUnknownBookings_ReturnsKnownOnesWithNameRoomAndDates()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        IReadOnlyList<StaySummary> stays = repository.GetStaySummaries([58, 999, 1]);

        // Assert
        Assert.Equal(
            [
                new StaySummary(1, 1, "Trần Quốc Bảo", "501", new DateTime(2026, 4, 6), new DateTime(2026, 4, 10)),
                new StaySummary(58, 2, "Kim Min-jun", "503", new DateTime(2026, 11, 30), new DateTime(2026, 12, 7)),
            ],
            stays);
    }

    [Fact]
    public void GetStaySummaries_EmptyList_ReturnsEmpty()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        IReadOnlyList<StaySummary> stays = repository.GetStaySummaries([]);

        // Assert
        Assert.Empty(stays);
    }

    // Writes straight to the temporary database, outside any repository, as a test fixture.
    private static void AddRoom(TestDatabase database, int id, string number, int floor, int roomTypeId)
    {
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "INSERT INTO rooms (Id, Number, Floor, RoomTypeId) VALUES ($id, $number, $floor, $type);";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$number", number);
        command.Parameters.AddWithValue("$floor", floor);
        command.Parameters.AddWithValue("$type", roomTypeId);
        command.ExecuteNonQuery();
    }
}
