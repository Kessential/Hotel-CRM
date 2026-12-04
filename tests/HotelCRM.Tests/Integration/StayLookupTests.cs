using HotelCRM.BLL.Queries;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="StayLookup"/>, the class TV1's ticket and survey pages use in place of
/// <c>FakeStayLookup</c>, on the seeded temporary database (P3, TV2); not one of the four integration cases of
/// PLAN 5.8. Expected values are read by hand from the [TV2] block of seed.sql.
/// </summary>
public class StayLookupTests
{
    [Theory]
    [InlineData(2, 20, true)]   // booking 58: customer 2 is checked in to room 503
    [InlineData(2, 19, false)]  // room 502 is not the customer's
    [InlineData(1, 20, false)]  // room 503 is another guest's
    [InlineData(1, 18, false)]  // room 501: customer 1 has a checked-out (1) and a reserved (60) booking only
    public void IsRoomInActiveStay_SeededBookings_TrueOnlyForTheCheckedInRoom(int customerId, int roomId, bool expected)
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayLookup lookup = CreateLookup(unitOfWork);

        // Act
        bool inStay = lookup.IsRoomInActiveStay(customerId, roomId);

        // Assert
        Assert.Equal(expected, inStay);
    }

    [Fact]
    public void GetActiveRooms_GuestStayingNow_ReturnsRoomIdAndNumber()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayLookup lookup = CreateLookup(unitOfWork);

        // Act
        IReadOnlyDictionary<int, string> rooms = lookup.GetActiveRooms(2);

        // Assert
        Assert.Equal(new Dictionary<int, string> { [20] = "503" }, rooms);
    }

    [Fact]
    public void GetActiveRooms_GuestWithPastAndReservedStaysOnly_ReturnsEmpty()
    {
        // Arrange: customer 1 has checked-out and reserved bookings, none checked in.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayLookup lookup = CreateLookup(unitOfWork);

        // Act
        IReadOnlyDictionary<int, string> rooms = lookup.GetActiveRooms(1);

        // Assert
        Assert.Empty(rooms);
    }

    [Fact]
    public void GetRoomNumber_UnknownRoom_ThrowsNotFound()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayLookup lookup = CreateLookup(unitOfWork);

        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => lookup.GetRoomNumber(99));

        // Assert
        Assert.Equal("Không tìm thấy phòng 99.", exception.Message);
    }

    [Fact]
    public void GetRoomNumber_SeededRoom_ReturnsItsNumber()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayLookup lookup = CreateLookup(unitOfWork);

        // Act
        string number = lookup.GetRoomNumber(13);

        // Assert
        Assert.Equal("401", number);
    }

    [Fact]
    public void GetRoomNumbers_KnownAndUnknownIds_ReturnsKnownOnes()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayLookup lookup = CreateLookup(unitOfWork);

        // Act
        IReadOnlyDictionary<int, string> numbers = lookup.GetRoomNumbers([14, 99, 1]);

        // Assert
        Assert.Equal(new Dictionary<int, string> { [1] = "201", [14] = "402" }, numbers);
    }

    [Fact]
    public void GetStays_KnownAndUnknownBookings_ReturnsKnownOnesKeyedByBooking()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayLookup lookup = CreateLookup(unitOfWork);

        // Act
        IReadOnlyDictionary<int, StaySummary> stays = lookup.GetStays([58, 999]);

        // Assert
        Assert.Equal(
            new Dictionary<int, StaySummary>
            {
                [58] = new StaySummary(58, 2, "Kim Min-jun", "503", new DateTime(2026, 11, 30), new DateTime(2026, 12, 7)),
            },
            stays);
    }

    private static StayLookup CreateLookup(UnitOfWork unitOfWork)
    {
        return new StayLookup(new RoomRepository(unitOfWork), new BookingRepository(unitOfWork));
    }
}
