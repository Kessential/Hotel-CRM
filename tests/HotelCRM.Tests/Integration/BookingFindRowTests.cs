using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Hotel;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="BookingRepository.FindRow"/>, the header of the stay detail of frm203, on the seeded temporary
/// database; not one of the four integration cases of PLAN 5.8. Booking 58 is read by hand from seed.sql: customer 2
/// Kim Min-jun, room 503 (Suite), 30/11 to 07/12/2026 = 7 nights at 5,000,000 = 35,000,000, checked in.
/// </summary>
public class BookingFindRowTests
{
    [Fact]
    public void FindRow_Booking58_ReturnsTheGridRow()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        BookingRow? row = new BookingRepository(unitOfWork).FindRow(58);

        // Assert
        Assert.NotNull(row);
        Assert.Equal(2, row.CustomerId);
        Assert.Equal("Kim Min-jun", row.CustomerName);
        Assert.Equal("503", row.RoomNumber);
        Assert.Equal("Suite", row.RoomTypeName);
        Assert.Equal(new DateTime(2026, 11, 30), row.CheckInDate);
        Assert.Equal(new DateTime(2026, 12, 7), row.CheckOutDate);
        Assert.Equal(7, row.Nights);
        Assert.Equal(5_000_000m, row.RatePerNight);
        Assert.Equal(35_000_000m, row.Amount);
        Assert.Equal(BookingStatus.CheckedIn, row.Status);
    }

    [Fact]
    public void FindRow_NoSuchBooking_ReturnsNull()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act and assert
        Assert.Null(new BookingRepository(unitOfWork).FindRow(999));
    }
}
