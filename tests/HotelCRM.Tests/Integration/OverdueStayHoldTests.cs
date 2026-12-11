using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Q8 for guests past the check-out day, on the seeded temporary database (TV2); not one of the four integration
/// cases of PLAN 5.8. Expected values read by hand from seed.sql: 50 rooms; five stays still checked in, 58 room 503
/// (out 07/12), 59 room 302 (out 05/12), 62 room 201 (out 06/12), 63 room 401 (out 06/12), 64 room 402 (out 04/12);
/// no reservation touches 05/12–10/12.
/// </summary>
public class OverdueStayHoldTests
{
    // Seed account "letan" and room 402.
    private const int ReceptionistId = 3;
    private const int Room402Id = 14;

    [Fact]
    public void FindAvailableRooms_OnTheEighth_LeavesOutTheFiveRoomsOfOverdueGuests()
    {
        // Arrange: on 08/12 all five guests are past their check-out day.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new DateTime(2026, 12, 8, 9, 0, 0));
        Employee receptionist = new EmployeeRepository(unitOfWork).FindById(ReceptionistId)!;

        // Act
        IReadOnlyList<Room> free = service.FindAvailableRooms(receptionist, new DateTime(2026, 12, 8), new DateTime(2026, 12, 9));

        // Assert
        Assert.Equal(45, free.Count);
        Assert.DoesNotContain(free, room => room.Number is "201" or "302" or "401" or "402" or "503");
    }

    [Fact]
    public void FindAvailableRooms_FromTomorrow_OverdueGuestsHoldNoRoom()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new DateTime(2026, 12, 8, 9, 0, 0));
        Employee receptionist = new EmployeeRepository(unitOfWork).FindById(ReceptionistId)!;

        // Act
        IReadOnlyList<Room> free = service.FindAvailableRooms(receptionist, new DateTime(2026, 12, 9), new DateTime(2026, 12, 10));

        // Assert
        Assert.Equal(50, free.Count);
    }

    [Fact]
    public void FindAvailableRooms_OnTheFifth_GuestDueOutTodayFreesTheRoom()
    {
        // Arrange: on 05/12, 58, 62, 63 are within their dates, 64 is overdue, 59 leaves today.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new DateTime(2026, 12, 5, 9, 0, 0));
        Employee receptionist = new EmployeeRepository(unitOfWork).FindById(ReceptionistId)!;

        // Act
        IReadOnlyList<Room> free = service.FindAvailableRooms(receptionist, new DateTime(2026, 12, 5), new DateTime(2026, 12, 6));

        // Assert
        Assert.Equal(46, free.Count);
        Assert.Contains(free, room => room.Number == "302");
        Assert.DoesNotContain(free, room => room.Number == "402");
    }

    [Fact]
    public void Book_RoomOfAnOverdueGuest_RefusedAndNothingSaved()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new DateTime(2026, 12, 8, 9, 0, 0));
        Employee receptionist = new EmployeeRepository(unitOfWork).FindById(ReceptionistId)!;
        var bookings = new BookingRepository(unitOfWork);
        int before = bookings.FindForDates(new DateTime(2026, 12, 8), new DateTime(2026, 12, 9), Room402Id).Count;

        // Act
        var error = Assert.Throws<BusinessRuleException>(() => service.Book(
            receptionist, customerId: 1, Room402Id, new DateTime(2026, 12, 8), new DateTime(2026, 12, 9)));

        // Assert
        Assert.Equal(
            "Phòng 402 còn khách ở quá ngày trả phòng 04/12/2026 (đặt phòng 64). Trả phòng cho khách này trước.",
            error.Message);
        Assert.Equal(before, bookings.FindForDates(new DateTime(2026, 12, 8), new DateTime(2026, 12, 9), Room402Id).Count);
    }

    private static StayService NewService(UnitOfWork unitOfWork, DateTime now)
    {
        return new StayService(
            new RoomRepository(unitOfWork),
            new BookingRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            new PointTransactionRepository(unitOfWork),
            new InteractionRepository(unitOfWork),
            new FakeSurveyScheduler(),
            unitOfWork,
            new FixedClock(now));
    }
}
