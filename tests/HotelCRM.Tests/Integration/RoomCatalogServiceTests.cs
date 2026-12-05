using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of the room catalogue of <see cref="StayService"/> (F6.1) on the seeded temporary database
/// (P3, TV2); not one of the four integration cases of PLAN 5.8. Expected rows are read by hand from seed.sql:
/// room types 1 "Tiêu chuẩn" and 4 "Suite" (5.000.000đ), rooms 201 and 503 (Id 20), booking 58 in room 503.
/// </summary>
public class RoomCatalogServiceTests
{
    // Seed accounts "admin" and "quanly".
    private const int AdminId = 1;
    private const int ManagerId = 2;

    [Fact]
    public void SaveRoomAndType_NewOnes_AreStoredTogetherWithTheirFields()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork);
        Employee admin = Account(unitOfWork, AdminId);

        // Act
        int typeId = service.SaveRoomType(admin, null, "Tổng thống", 9_000_000m, 4);
        int roomId = service.SaveRoom(admin, null, typeId, "601", 6);

        // Assert
        Room room = new RoomRepository(unitOfWork).FindById(roomId)!;
        Assert.Equal("601", room.Number);
        Assert.Equal(6, room.Floor);
        Assert.Equal("Tổng thống", room.RoomType.Name);
        Assert.Equal(9_000_000m, room.RoomType.PricePerNight);
    }

    [Fact]
    public void SaveRoomType_NewPrice_KeepsThePriceOfBookingsAlreadyMade()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork);

        // Act: the type keeps its own name, which must not count as taken.
        service.SaveRoomType(Account(unitOfWork, AdminId), 4, "Suite", 6_000_000m, 2);

        // Assert
        Assert.Equal(6_000_000m, new RoomRepository(unitOfWork).FindRoomType(4)!.PricePerNight);
        Assert.Equal(5_000_000m, new BookingRepository(unitOfWork).FindById(58)!.RatePerNight);
    }

    [Fact]
    public void SaveRoomType_NameOfAnotherType_Refused()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork);
        Employee admin = Account(unitOfWork, AdminId);

        // Act
        var thrown = Assert.Throws<BusinessRuleException>(
            () => service.SaveRoomType(admin, 4, "tiêu chuẩn", 5_000_000m, 2));

        // Assert
        Assert.Equal("Tên loại phòng tiêu chuẩn đã được dùng.", thrown.Message);
        Assert.Equal("Suite", new RoomRepository(unitOfWork).FindRoomType(4)!.Name);
    }

    [Fact]
    public void SaveRoom_NumberOfAnotherRoom_Refused()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork);
        Employee admin = Account(unitOfWork, AdminId);

        // Act
        var thrown = Assert.Throws<BusinessRuleException>(() => service.SaveRoom(admin, 20, 4, "201", 5));

        // Assert
        Assert.Equal("Số phòng 201 đã được dùng.", thrown.Message);
        Assert.Equal("503", new RoomRepository(unitOfWork).FindById(20)!.Number);
    }

    [Fact]
    public void SaveRoomType_Manager_NotAllowed()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork);
        Employee manager = Account(unitOfWork, ManagerId);

        // Act and assert
        Assert.Throws<AuthorizationException>(() => service.SaveRoomType(manager, null, "Tổng thống", 9_000_000m, 4));
        Assert.Equal(4, new RoomRepository(unitOfWork).GetRoomTypes().Count);
    }

    private static StayService NewService(UnitOfWork unitOfWork)
    {
        return new StayService(
            new RoomRepository(unitOfWork),
            new BookingRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            new PointTransactionRepository(unitOfWork),
            new InteractionRepository(unitOfWork),
            new FakeSurveyScheduler(),
            unitOfWork,
            new FixedClock(new DateTime(2026, 12, 5, 9, 0, 0)));
    }

    private static Employee Account(UnitOfWork unitOfWork, int employeeId)
    {
        return new EmployeeRepository(unitOfWork).FindById(employeeId)!;
    }
}
