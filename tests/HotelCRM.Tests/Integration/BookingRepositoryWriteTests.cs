using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Hotel;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks loading, saving and the Q8/Q13 lookups of <see cref="BookingRepository"/> on the seeded temporary database
/// (P3, TV2); not one of the four integration cases of PLAN 5.8. Expected rows are read by hand from seed.sql.
/// </summary>
public class BookingRepositoryWriteTests
{
    [Fact]
    public void FindById_CheckedInBooking_RestoresStatusPriceAndTimes()
    {
        // Arrange: booking 58, customer 2 in room 503 (Id 20), 30/11-07/12, checked in 30/11 15:46.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        Booking? booking = repository.FindById(58);

        // Assert
        Assert.NotNull(booking);
        Assert.Equal(BookingStatus.CheckedIn, booking.Status);
        Assert.Equal(2, booking.CustomerId);
        Assert.Equal(20, booking.RoomId);
        Assert.Equal(new DateTime(2026, 11, 30), booking.CheckInDate);
        Assert.Equal(new DateTime(2026, 12, 7), booking.CheckOutDate);
        Assert.Equal(5000000m, booking.RatePerNight);
        Assert.Equal(new DateTime(2026, 11, 30, 15, 46, 0), booking.CheckedInAt);
        Assert.Null(booking.CheckedOutAt);
    }

    [Fact]
    public void FindForDates_AllRoomsOnThirdAndFourthOfDecember_FiveStaysInProgress()
    {
        // Arrange: 58, 59, 62, 63 run past 04/12; 64 checks out on 04/12 and still touches the range.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        IReadOnlyList<Booking> bookings = repository.FindForDates(new DateTime(2026, 12, 3), new DateTime(2026, 12, 4), null);

        // Assert
        Assert.Equal([58, 59, 62, 63, 64], bookings.Select(booking => booking.Id).Order());
    }

    [Fact]
    public void FindForDates_OverlappingReservedBooking_RoomRefusesTheDates()
    {
        // Arrange: room 501 (Id 18) is Reserved 20/12-23/12 by booking 60.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var bookings = new BookingRepository(unitOfWork);
        Room room = new RoomRepository(unitOfWork).FindById(18)!;
        DateTime checkIn = new(2026, 12, 21);
        DateTime checkOut = new(2026, 12, 24);

        // Act
        IReadOnlyList<Booking> found = bookings.FindForDates(checkIn, checkOut, room.Id);

        // Assert
        Assert.Equal([60], found.Select(booking => booking.Id));
        Assert.False(room.IsAvailable(checkIn, checkOut, found, today: checkIn));
    }

    [Fact]
    public void FindForDates_StayStartingOnTheCheckOutDay_IsInTheWideCutButRoomIsFree()
    {
        // Arrange: booking 60 leaves room 501 on 23/12; a stay 23/12-25/12 only touches it (half-open ranges, Q8).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var bookings = new BookingRepository(unitOfWork);
        Room room = new RoomRepository(unitOfWork).FindById(18)!;
        DateTime checkIn = new(2026, 12, 23);
        DateTime checkOut = new(2026, 12, 25);

        // Act
        IReadOnlyList<Booking> found = bookings.FindForDates(checkIn, checkOut, room.Id);

        // Assert: the repository returns it, the Domain decides it does not block.
        Assert.Equal([60], found.Select(booking => booking.Id));
        Assert.True(room.IsAvailable(checkIn, checkOut, found, today: checkIn));
    }

    [Fact]
    public void FindForDates_OnlyACancelledBooking_RoomIsFree()
    {
        // Arrange: room 305 (Id 11) had booking 54 for 20/11-22/11, cancelled.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var bookings = new BookingRepository(unitOfWork);
        Room room = new RoomRepository(unitOfWork).FindById(11)!;
        DateTime checkIn = new(2026, 11, 20);
        DateTime checkOut = new(2026, 11, 22);

        // Act
        IReadOnlyList<Booking> found = bookings.FindForDates(checkIn, checkOut, room.Id);

        // Assert
        Booking cancelled = Assert.Single(found);
        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);
        Assert.True(room.IsAvailable(checkIn, checkOut, found, today: checkIn));
    }

    [Theory]
    [InlineData(30, true)] // only booking 57, cancelled: Q13 still counts it
    [InlineData(1, true)]
    [InlineData(29, false)] // the only customer without a booking
    public void HasAnyForCustomer_Seed_CountsEveryStatus(int customerId, bool expected)
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        bool hasAny = repository.HasAnyForCustomer(customerId);

        // Assert
        Assert.Equal(expected, hasAny);
    }

    [Fact]
    public void AddThenCheckInAndCheckOut_EachStepReadsBackAsSaved()
    {
        // Arrange: customer 12 books room 305 (Id 11, Deluxe đôi, 1,250,000) for 10/12-12/12; the seed ends at booking 67.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);
        Room room = new RoomRepository(unitOfWork).FindById(11)!;
        var booking = new Booking(
            0, 12, room, new DateTime(2026, 12, 10), new DateTime(2026, 12, 12), 3, new DateTime(2026, 12, 4, 9, 0, 0));

        // Act
        int id = repository.Add(booking);
        Booking reserved = repository.FindById(id)!;
        BookingStatus statusAfterAdd = reserved.Status;
        reserved.CheckIn(new DateTime(2026, 12, 10, 14, 5, 0));
        repository.Update(reserved);
        Booking checkedIn = repository.FindById(id)!;
        checkedIn.CheckOut(new DateTime(2026, 12, 12, 11, 20, 0));
        repository.Update(checkedIn);
        Booking checkedOut = repository.FindById(id)!;

        // Assert
        Assert.Equal(68, id);
        Assert.Equal(BookingStatus.Reserved, statusAfterAdd);
        Assert.Equal(1250000m, checkedOut.RatePerNight);
        Assert.Equal(2500000m, checkedOut.TotalAmount);
        Assert.Equal(BookingStatus.CheckedOut, checkedOut.Status);
        Assert.Equal(new DateTime(2026, 12, 10, 14, 5, 0), checkedOut.CheckedInAt);
        Assert.Equal(new DateTime(2026, 12, 12, 11, 20, 0), checkedOut.CheckedOutAt);
        Assert.Equal(new DateTime(2026, 12, 4, 9, 0, 0), checkedOut.CreatedAt);
    }

    [Fact]
    public void Update_Cancel_ReadBackCancelledWithoutTimes()
    {
        // Arrange: booking 61 is Reserved.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);
        Booking booking = repository.FindById(61)!;
        booking.Cancel();

        // Act
        repository.Update(booking);
        Booking saved = repository.FindById(61)!;

        // Assert
        Assert.Equal(BookingStatus.Cancelled, saved.Status);
        Assert.Null(saved.CheckedInAt);
        Assert.Null(saved.CheckedOutAt);
    }
}
