using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Paging;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks the booking grid (frm203) and the "Lưu trú" tab (frm201) of <see cref="BookingRepository"/> on the seeded
/// temporary database (P3, TV2); not one of the four integration cases of PLAN 5.8. Seed: 67 bookings, 53 CheckedOut,
/// 5 CheckedIn, 5 Reserved, 4 Cancelled.
/// </summary>
public class BookingSearchPageTests
{
    [Fact]
    public void SearchPage_StatusCheckedIn_TheFiveStaysInProgress()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        PagedResult<BookingRow> result = repository.SearchPage(
            new BookingFilter(Status: BookingStatus.CheckedIn), new PageRequest(1));

        // Assert
        Assert.Equal(5, result.TotalCount);
        Assert.Equal([58, 59, 62, 63, 64], result.Items.Select(row => row.Id));
    }

    [Fact]
    public void SearchPage_FromAndToSameDay_KeepsStaysWithANightThatDay()
    {
        // Arrange: on 04/12, 58, 59, 62 and 63 have a night; 64 checks out that morning, so it has none.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);
        DateTime day = new(2026, 12, 4);

        // Act
        PagedResult<BookingRow> result = repository.SearchPage(new BookingFilter(From: day, To: day), new PageRequest(1));

        // Assert
        Assert.Equal([58, 59, 62, 63], result.Items.Select(row => row.Id));
    }

    [Fact]
    public void SearchPage_CustomerKeyword_MatchesNameOfTheGuest()
    {
        // Arrange: Kiều Thị Thảo (23) has bookings 38, 50 and 64.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        PagedResult<BookingRow> result = repository.SearchPage(
            new BookingFilter(CustomerKeyword: "Kiều"), new PageRequest(1));

        // Assert
        Assert.Equal(3, result.TotalCount);
        Assert.Equal([38, 50, 64], result.Items.Select(row => row.Id));
    }

    [Fact]
    public void SearchPage_SortByAmountDescending_LongestSuiteStayFirstWithJoinedColumns()
    {
        // Arrange: booking 58, 7 nights x 5,000,000 in Suite 503 = 35,000,000, the largest amount.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        PagedResult<BookingRow> result = repository.SearchPage(
            new BookingFilter(), new PageRequest(1, 1, nameof(BookingRow.Amount), descending: true));

        // Assert
        Assert.Equal(67, result.TotalCount);
        BookingRow row = Assert.Single(result.Items);
        Assert.Equal(58, row.Id);
        Assert.Equal("Kim Min-jun", row.CustomerName);
        Assert.Equal("503", row.RoomNumber);
        Assert.Equal("Suite", row.RoomTypeName);
        Assert.Equal(7, row.Nights);
        Assert.Equal(5000000m, row.RatePerNight);
        Assert.Equal(35000000m, row.Amount);
        Assert.Equal(BookingStatus.CheckedIn, row.Status);
    }

    [Fact]
    public void GetByCustomer_CustomerTwentyThree_LatestCheckInFirstWithFixedPrices()
    {
        // Arrange: 64 (02/12, Gia đình 2,500,000), 50 (12/11, Tiêu chuẩn 800,000), 38 (22/10, Gia đình 2,500,000).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        IReadOnlyList<BookingRow> rows = repository.GetByCustomer(23);

        // Assert
        Assert.Equal([64, 50, 38], rows.Select(row => row.Id));
        Assert.Equal([2500000m, 800000m, 2500000m], rows.Select(row => row.RatePerNight));
        Assert.Equal(4000000m, rows[1].Amount);
    }

    [Fact]
    public void GetByCustomer_BookingMadeBeforeThePriceChange_AmountUsesTheFixedPrice()
    {
        // Arrange: booking 8 (customer 7), Deluxe đôi 302, 04/05-07/05 at 1,150,000. At today's 1,250,000 the
        // amount would be 3,750,000 instead of 3 x 1,150,000 = 3,450,000.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new BookingRepository(unitOfWork);

        // Act
        BookingRow row = Assert.Single(repository.GetByCustomer(7), booking => booking.Id == 8);

        // Assert
        Assert.Equal(3, row.Nights);
        Assert.Equal(1150000m, row.RatePerNight);
        Assert.Equal(3450000m, row.Amount);
    }
}
