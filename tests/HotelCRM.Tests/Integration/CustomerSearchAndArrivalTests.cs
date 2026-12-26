using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Paging;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Integration;

public class CustomerSearchAndArrivalTests
{
    [Theory]
    [InlineData("NGUYEN VAN AN")]
    [InlineData("nguyễn văn an")]
    public void CustomerName_MatchesAcrossPickersStaysAndSpending(string keyword)
    {
        using var database = CustomerReportTestData.Create();
        using var work = database.CreateUnitOfWork();
        var customers = new CustomerRepository(work);
        Assert.Equal(1, Assert.Single(customers.Search(keyword, 10)).Id);
        Assert.Equal(1, Assert.Single(customers.FindIds(keyword)));
        var bookings = new BookingRepository(work).SearchPage(
            new BookingFilter(CustomerKeyword: keyword), new PageRequest(1));
        Assert.Equal(3, bookings.TotalCount);
        Assert.All(bookings.Items, row => Assert.Equal(1, row.CustomerId));
        Assert.Equal("Nguyễn Văn An", Assert.Single(new CustomerReportQuery(work)
            .GetCustomerSpending(keyword, null)).FullName);
    }

    [Fact]
    public void Home_LateArrivalsExcludeTodayFutureExpiredAndCancelled()
    {
        using var database = CustomerReportTestData.Create();
        CustomerCareTestRows.Run(database, """
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight,
                                  Status, CreatedById, CreatedAt) VALUES
                (7, 1, 3, '2026-12-05', '2026-12-07', 1000000, 'Reserved', 1, '2026-12-01 08:00:00'),
                (8, 2, 4, '2026-12-04', '2026-12-06', 1000000, 'Reserved', 1, '2026-12-01 08:00:00'),
                (9, 3, 2, '2026-12-03', '2026-12-05', 1000000, 'Reserved', 1, '2026-12-01 08:00:00'),
                (10, 3, 2, '2026-12-06', '2026-12-08', 1000000, 'Reserved', 1, '2026-12-01 08:00:00'),
                (11, 3, 2, '2026-12-04', '2026-12-07', 1000000, 'Cancelled', 1, '2026-12-01 08:00:00');
            """);
        using var work = database.CreateUnitOfWork();
        var service = new StayService(new RoomRepository(work), new BookingRepository(work),
            new CustomerRepository(work), new PointTransactionRepository(work), new InteractionRepository(work),
            new FakeSurveyScheduler(), work, new FixedClock(new DateTime(2026, 12, 5, 12, 0, 0)));

        var stats = service.GetHomeStats();

        Assert.Equal(7, Assert.Single(stats.ArrivingToday).Id);
        Assert.Equal(8, Assert.Single(stats.LateArrivals).Id);
        Assert.Equal(5, Assert.Single(stats.DueOut).Id);
    }
}
