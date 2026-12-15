using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;

namespace HotelCRM.Tests.Customers;

/// <summary>TC2-03: Q8 no double booking, with half-open ranges [check-in, check-out).</summary>
public class RoomTests
{
    private static readonly DateTime Dec10 = new(2026, 12, 10);
    private static readonly DateTime Dec11 = new(2026, 12, 11);
    private static readonly DateTime Dec12 = new(2026, 12, 12);
    private static readonly DateTime Dec13 = new(2026, 12, 13);
    private static readonly DateTime Dec14 = new(2026, 12, 14);

    [Fact]
    [Trait("TC", "TC2-03")]
    public void EnsureAvailable_OverlappingDates_ThrowsBusinessRule()
    {
        // Arrange: room 305 is booked 10–12.
        Room room = CustomerTestData.NewRoom();
        Booking existing = CustomerTestData.NewBooking(room, Dec10, Dec12);

        // Act + Assert: 11–13 shares the night of the 11th.
        Assert.Throws<BusinessRuleException>(() => room.EnsureAvailable(Dec11, Dec13, new[] { existing }, CustomerTestData.Now));
    }

    [Fact]
    [Trait("TC", "TC2-03")]
    public void EnsureAvailable_StartingOnCheckOutDay_DoesNotThrow()
    {
        // Arrange: room 305 is booked 10–12.
        Room room = CustomerTestData.NewRoom();
        Booking existing = CustomerTestData.NewBooking(room, Dec10, Dec12);

        // Act: 12–14 starts the day the other guest leaves.
        room.EnsureAvailable(Dec12, Dec14, new[] { existing }, CustomerTestData.Now);

        // Assert
        Assert.True(room.IsAvailable(Dec12, Dec14, new[] { existing }, CustomerTestData.Now));
    }

    [Fact]
    [Trait("TC", "TC2-03")]
    public void EnsureAvailable_SameDatesAfterCancellation_DoesNotThrow()
    {
        // Arrange: the 10–12 booking was cancelled, so it no longer holds the room.
        Room room = CustomerTestData.NewRoom();
        Booking cancelled = CustomerTestData.NewBooking(room, Dec10, Dec12);
        cancelled.Cancel();

        // Act + Assert
        room.EnsureAvailable(Dec10, Dec12, new[] { cancelled }, CustomerTestData.Now);
        Assert.True(room.IsAvailable(Dec10, Dec12, new[] { cancelled }, CustomerTestData.Now));
    }

    [Fact]
    public void EnsureAvailable_OtherRoomBooked_DoesNotThrow()
    {
        // Arrange: room 306 (same type) is booked 10–12; room 305 is not.
        Room room305 = CustomerTestData.NewRoom();
        Room room306 = new(2, "306", 3, room305.RoomType);
        Booking other = CustomerTestData.NewBooking(room306, Dec10, Dec12);

        // Act + Assert
        room305.EnsureAvailable(Dec10, Dec12, new[] { other }, CustomerTestData.Now);
    }

    [Fact]
    public void PriceFor_ThreeNights_ThreeTimesThePricePerNight()
    {
        // Arrange: room 305 is 1.250.000đ per night.
        Room room = CustomerTestData.NewRoom();

        // Act: nights of the 10th, 11th and 12th; the hours do not count.
        decimal price = room.PriceFor(Dec10.AddHours(14), Dec13.AddHours(9));

        // Assert
        Assert.Equal(3_750_000m, price);
    }

    [Fact]
    public void PriceFor_CheckOutOnCheckInDay_ThrowsValidation()
    {
        // Arrange
        Room room = CustomerTestData.NewRoom();

        // Act + Assert
        Assert.Throws<ValidationException>(() => room.PriceFor(Dec10, Dec10));
    }

    // A guest past the check-out day (Q8, Booking.HoldsRoomUntil). Booking 1: room 305, 02/12–04/12, checked in on
    // 02/12 at 14:00 and not checked out. Expected values by hand: on 08/12 the room is held through the night of
    // 08/12, so 08–09 is refused and 09–10 is free; on 04/12 the guest is due out, not late, so 04–05 is free.
    private static readonly DateTime Dec2 = new(2026, 12, 2);
    private static readonly DateTime Dec4 = new(2026, 12, 4);
    private static readonly DateTime Dec5 = new(2026, 12, 5);
    private static readonly DateTime Dec8 = new(2026, 12, 8);
    private static readonly DateTime Dec9 = new(2026, 12, 9);

    private static (Room Room, Booking Stay) GuestInRoomSinceDec2()
    {
        Room room = CustomerTestData.NewRoom();
        Booking stay = CustomerTestData.NewBooking(room, Dec2, Dec4);
        stay.CheckIn(Dec2.AddHours(14));
        return (room, stay);
    }

    [Fact]
    [Trait("TC", "TC2-03")]
    public void EnsureAvailable_GuestPastCheckOutDayStillInTheRoom_ThrowsBusinessRuleNamingTheStay()
    {
        // Arrange
        (Room room, Booking stay) = GuestInRoomSinceDec2();

        // Act
        var error = Assert.Throws<BusinessRuleException>(() => room.EnsureAvailable(Dec8, Dec9, new[] { stay }, Dec8));

        // Assert
        Assert.Equal(
            "Phòng 305 còn khách ở quá ngày trả phòng 04/12/2026 (đặt phòng 1). Trả phòng cho khách này trước.",
            error.Message);
    }

    [Fact]
    [Trait("TC", "TC2-03")]
    public void IsAvailable_GuestPastCheckOutDay_HoldsTheRoomOnlyThroughTonight()
    {
        // Arrange
        (Room room, Booking stay) = GuestInRoomSinceDec2();

        // Act + Assert: the night of 09/12 is not held.
        Assert.True(room.IsAvailable(Dec9, Dec9.AddDays(1), new[] { stay }, Dec8));
    }

    [Fact]
    [Trait("TC", "TC2-03")]
    public void IsAvailable_GuestDueOutToday_RoomFreeForAGuestComingToday()
    {
        // Arrange
        (Room room, Booking stay) = GuestInRoomSinceDec2();

        // Act + Assert
        Assert.False(stay.IsOverdue(Dec4));
        Assert.True(room.IsAvailable(Dec4, Dec5, new[] { stay }, Dec4));
    }

    [Fact]
    [Trait("TC", "TC2-03")]
    public void IsAvailable_ReservationNeverCheckedIn_DoesNotHoldTheRoomAfterItsDates()
    {
        // Arrange: booked 02–04, the guest never came; only a guest in the room is held past the dates.
        Room room = CustomerTestData.NewRoom();
        Booking noShow = CustomerTestData.NewBooking(room, Dec2, Dec4);

        // Act + Assert
        Assert.Equal(Dec4, noShow.HoldsRoomUntil(Dec8));
        Assert.True(room.IsAvailable(Dec8, Dec9, new[] { noShow }, Dec8));
    }
}
