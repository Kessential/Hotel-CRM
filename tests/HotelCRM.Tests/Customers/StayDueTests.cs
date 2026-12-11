using HotelCRM.Domain.Hotel;

namespace HotelCRM.Tests.Customers;

/// <summary>
/// "Quá hạn trả" and "Cần trả phòng" of a stay (<see cref="BookingRow.IsOverdue"/>, <see cref="BookingRow.IsDueOut"/>)
/// and the same reading of a room cell (<see cref="RoomMapRow"/>), on 06/12/2026. Expected values from the hand table:
/// <code>
/// status      check-out   overdue  due out
/// CheckedIn   05/12       yes      yes      left yesterday, still in the room
/// CheckedIn   06/12       no       yes      leaves today
/// CheckedIn   07/12       no       no       leaves tomorrow
/// Reserved    05/12       no       no       never came: not in the room
/// CheckedOut  05/12       no       no       already gone
/// </code>
/// </summary>
public class StayDueTests
{
    private static readonly DateTime Dec06 = new(2026, 12, 6, 15, 30, 0); // the time of day must not matter

    [Theory]
    [InlineData(BookingStatus.CheckedIn, 5, true, true)]
    [InlineData(BookingStatus.CheckedIn, 6, false, true)]
    [InlineData(BookingStatus.CheckedIn, 7, false, false)]
    [InlineData(BookingStatus.Reserved, 5, false, false)]
    [InlineData(BookingStatus.CheckedOut, 5, false, false)]
    public void IsOverdueAndIsDueOut_OnTheSixth_FollowTheHandTable(
        BookingStatus status, int checkOutDay, bool overdue, bool dueOut)
    {
        // Arrange
        BookingRow row = Row(status, new DateTime(2026, 12, checkOutDay));

        // Act and Assert
        Assert.Equal(overdue, row.IsOverdue(Dec06));
        Assert.Equal(dueOut, row.IsDueOut(Dec06));
    }

    [Theory]
    [InlineData(BookingStatus.CheckedIn, 5, true)]
    [InlineData(BookingStatus.CheckedIn, 6, false)]
    [InlineData(BookingStatus.Reserved, 5, false)]
    public void RoomIsOverdue_OnTheSixth_FollowsTheHandTable(BookingStatus status, int checkOutDay, bool overdue)
    {
        // Arrange
        RoomMapRow room = Room(status, new DateTime(2026, 12, 2), new DateTime(2026, 12, checkOutDay));

        // Act and Assert
        Assert.Equal(overdue, room.IsOverdue(Dec06));
    }

    [Theory]
    [InlineData(5, true)]   // arrived late: the window 05/12 to 08/12 is open
    [InlineData(6, true)]   // arrives today
    [InlineData(7, false)]  // arrives tomorrow
    public void IsArrivalDue_ReservedRoom_OnlyFromTheCheckInDay(int checkInDay, bool due)
    {
        // Arrange
        RoomMapRow room = Room(BookingStatus.Reserved, new DateTime(2026, 12, checkInDay), new DateTime(2026, 12, 8));

        // Act and Assert
        Assert.Equal(due, room.IsArrivalDue(Dec06));
    }

    [Fact]
    public void IsArrivalDue_FreeRoom_IsFalse()
    {
        var room = new RoomMapRow(1, "305", 3, "Deluxe đôi", null, null, null, null, null);

        Assert.False(room.IsArrivalDue(Dec06));
    }

    private static BookingRow Row(BookingStatus status, DateTime checkOut)
    {
        return new BookingRow(1, 1, "Trần Minh Đức", 1, "305", "Deluxe đôi",
            new DateTime(2026, 12, 2), checkOut, (checkOut - new DateTime(2026, 12, 2)).Days, 1_250_000m, 0m, status);
    }

    private static RoomMapRow Room(BookingStatus status, DateTime checkIn, DateTime checkOut)
    {
        return new RoomMapRow(1, "305", 3, "Deluxe đôi", status, "Trần Minh Đức", checkIn, checkOut, 7);
    }
}
