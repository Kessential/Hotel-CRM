using HotelCRM.Business.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Customers;

/// <summary>
/// StayService over hand-written fakes: TC2-05 at service level (check-out earns points by tier, Q9) and the
/// service side of Q8 (a refused booking or check-out saves nothing).
/// </summary>
public class StayServiceTests
{
    private static readonly DateTime Dec1 = new(2026, 12, 1);
    private static readonly DateTime CheckOutTime = new(2026, 12, 11, 11, 0, 0);

    private readonly FakeBookingRepository _bookings = new();
    private readonly FakeRoomRepository _rooms = new();
    private readonly FakeCustomerRepository _customers = new();
    private readonly FakePointLedger _ledger = new();
    private readonly StayService _service;

    public StayServiceTests()
    {
        _service = new StayService(_bookings, _rooms, _customers, _ledger, new FakeStayQuery());
    }

    /// <summary>Customer 1 with <paramref name="lifetimePoints"/> already earned, and a checked-in booking of <paramref name="nights"/> nights at <paramref name="rate"/>.</summary>
    private Booking GuestInHouse(int lifetimePoints, decimal rate, int nights)
    {
        Customer customer = CustomerTestData.NewCustomer();
        if (lifetimePoints > 0)
        {
            customer.EarnPoints(lifetimePoints);
        }

        _customers.Items.Add(customer);
        Room room = new(1, "601", 6, new RoomType(4, "Suite", rate, 4));
        _rooms.Items.Add(room);
        Booking booking = new(10, customer.Id, room, Dec1, Dec1.AddDays(nights), CustomerTestData.ReceptionistId, Dec1.AddDays(-7));
        booking.CheckIn(Dec1.AddHours(14));
        _bookings.Items.Add(booking);
        return booking;
    }

    [Fact]
    public void CheckOut_Standard900Points42Million_Earns4200AndJumpsTwoTiersToGold()
    {
        // TC2-05: 10 nights x 4.200.000 = 42.000.000 đ; 42.000.000 / 10.000 x 1,0 = 4.200 points; 900 + 4.200 = 5.100 >= 5.000.
        Booking booking = GuestInHouse(lifetimePoints: 900, rate: 4_200_000m, nights: 10);

        int points = _service.CheckOut(booking.Id, CheckOutTime);

        Customer customer = _customers.Items.Single();
        Assert.Equal(4200, points);
        Assert.Equal((5100, GoldTier.TierName), (customer.LifetimePoints, customer.Tier.Name));
        PointTransaction line = Assert.Single(_ledger.Lines);
        Assert.Equal((PointReason.Stay, 4200, (int?)booking.Id), (line.Reason, line.Points, line.BookingId));
        Assert.Equal(BookingStatus.CheckedOut, booking.Status);
    }

    [Fact]
    public void CheckOut_SilverCustomer2Point5Million_EarnsAtSilverRate()
    {
        // TC2-05, second line: 2 nights x 1.250.000 = 2.500.000 đ; 250 x 1,2 = 300 points.
        Booking booking = GuestInHouse(lifetimePoints: 1200, rate: 1_250_000m, nights: 2);

        int points = _service.CheckOut(booking.Id, CheckOutTime);

        Assert.Equal(300, points);
        Assert.Equal(1500, _customers.Items.Single().LifetimePoints);
    }

    [Fact]
    public void CheckOut_BookingStillReserved_ThrowsAndWritesNothing()
    {
        Booking booking = GuestInHouse(lifetimePoints: 0, rate: 1_250_000m, nights: 2);
        Booking reserved = new(11, 1, _rooms.Items.Single(), Dec1.AddDays(20), Dec1.AddDays(22), CustomerTestData.ReceptionistId, Dec1);
        _bookings.Items.Add(reserved);

        Assert.Throws<BusinessRuleException>(() => _service.CheckOut(reserved.Id, CheckOutTime));

        Assert.Empty(_ledger.Lines);
        Assert.Equal((0, 0), (_bookings.SaveCount, _customers.SaveCount));
        Assert.Equal(BookingStatus.CheckedIn, booking.Status);
    }

    [Fact]
    public void Book_RoomHeldForOverlappingDates_ThrowsAndSavesNothing()
    {
        // The room is held 01/12–11/12 by the checked-in booking; 10/12–12/12 overlaps one night (Q8).
        GuestInHouse(lifetimePoints: 0, rate: 1_250_000m, nights: 10);

        Assert.Throws<BusinessRuleException>(() =>
            _service.Book(1, 1, Dec1.AddDays(9), Dec1.AddDays(11), CustomerTestData.ReceptionistId, Dec1));

        Assert.Single(_bookings.Items);
        Assert.Equal(0, _bookings.SaveCount);
    }

    [Fact]
    public void Book_RoomFreeFromCheckOutDay_SavesReservedBookingWithFixedRate()
    {
        // Half-open ranges: a new guest may arrive on the day the current one leaves (11/12).
        GuestInHouse(lifetimePoints: 0, rate: 1_250_000m, nights: 10);

        Booking booking = _service.Book(1, 1, Dec1.AddDays(10), Dec1.AddDays(12), CustomerTestData.ReceptionistId, Dec1);

        Assert.Equal((BookingStatus.Reserved, 1_250_000m, 2_500_000m), (booking.Status, booking.RatePerNight, booking.TotalAmount));
        Assert.Contains(booking, _bookings.Items);
    }
}
