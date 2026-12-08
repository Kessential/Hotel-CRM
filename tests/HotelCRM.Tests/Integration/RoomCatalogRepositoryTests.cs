using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks the room catalogue part of <see cref="RoomRepository"/> (frm202) on the seeded temporary database
/// (P3, TV2); not one of the four integration cases of PLAN 5.8. Seed: 4 room types, 50 rooms 101-605 on 6 floors.
/// </summary>
public class RoomCatalogRepositoryTests
{
    [Fact]
    public void GetRoomTypes_Seed_FourTypesByNameEachWithItsRoomsByNumber()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);

        // Act
        IReadOnlyList<RoomType> types = repository.GetRoomTypes();

        // Assert
        Assert.Equal(["Deluxe đôi", "Gia đình", "Suite", "Tiêu chuẩn"], types.Select(type => type.Name));
        Assert.Equal([15, 10, 5, 20], types.Select(type => type.Rooms.Count));
        RoomType deluxe = types[0];
        Assert.Equal(1250000m, deluxe.PricePerNight);
        Assert.Equal(2, deluxe.Capacity);
        Assert.Equal(
            ["301", "302", "303", "304", "305", "306", "307", "308", "309", "310", "601", "602", "603", "604", "605"],
            deluxe.Rooms.Select(room => room.Number));
        Assert.All(deluxe.Rooms, room => Assert.Same(deluxe, room.RoomType));
    }

    [Fact]
    public void AddRoomType_NoRoomsYet_StillListedWithEmptyRooms()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);

        // Act
        int id = repository.AddRoomType(new RoomType(0, "Junior Suite", 3200000m, 3));
        IReadOnlyList<RoomType> types = repository.GetRoomTypes();

        // Assert
        Assert.Equal(5, id);
        RoomType added = Assert.Single(types, type => type.Id == id);
        Assert.Equal("Junior Suite", added.Name);
        Assert.Equal(3200000m, added.PricePerNight);
        Assert.Empty(added.Rooms);
    }

    [Fact]
    public void UpdateRoomType_NewPrice_ReadBackButOldBookingsKeepTheirPrice()
    {
        // Arrange: booking 8 is in room 302 (Deluxe đôi) at the old price 1,150,000.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);
        var bookings = new BookingRepository(unitOfWork);

        // Act
        repository.UpdateRoomType(new RoomType(2, "Deluxe đôi", 1400000m, 3));
        RoomType? saved = repository.FindRoomType(2);

        // Assert
        Assert.NotNull(saved);
        Assert.Equal(1400000m, saved.PricePerNight);
        Assert.Equal(3, saved.Capacity);
        Assert.Equal(15, saved.Rooms.Count);
        Assert.Equal(1150000m, bookings.FindById(8)!.RatePerNight);
    }

    [Fact]
    public void AddRoom_NewSuiteRoom_ReadBackWithItsType()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);
        RoomType suite = repository.FindRoomType(4)!;

        // Act
        int id = repository.AddRoom(new Room(0, "506", 5, suite));
        Room? saved = repository.FindById(id);

        // Assert
        Assert.Equal(51, id);
        Assert.NotNull(saved);
        Assert.Equal("506", saved.Number);
        Assert.Equal("Suite", saved.RoomType.Name);
        Assert.Equal(6, repository.FindRoomType(4)!.Rooms.Count);
    }

    [Fact]
    public void UpdateRoom_NumberFloorAndType_ReadBack()
    {
        // Arrange: room 6 is 206, Tiêu chuẩn.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);
        RoomType family = repository.FindRoomType(3)!;

        // Act
        repository.UpdateRoom(new Room(6, "411", 4, family));
        Room saved = repository.FindById(6)!;

        // Assert
        Assert.Equal("411", saved.Number);
        Assert.Equal(4, saved.Floor);
        Assert.Equal("Gia đình", saved.RoomType.Name);
    }

    [Fact]
    public void AddRoom_NumberAlreadyUsed_UniqueColumnStopsItAsDataAccessException()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new RoomRepository(unitOfWork);
        RoomType deluxe = repository.FindRoomType(2)!;

        // Act
        var exception = Assert.Throws<DataAccessException>(() => repository.AddRoom(new Room(0, "305", 3, deluxe)));

        // Assert
        Assert.Equal("Không lưu được phòng 305.", exception.Message);
    }
}
