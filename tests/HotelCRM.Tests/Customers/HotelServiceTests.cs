using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;

namespace HotelCRM.Tests.Customers;

/// <summary>
/// The hotel service catalogue and the record of a guest using one (module 2 of the hotel services work): the data of
/// <see cref="HotelService"/>, and the rules of <see cref="HotelService.RecordUsage"/>: the guest must be in the house, the
/// service still offered, the quantity positive; the usage copies the price at that moment.
/// </summary>
public class HotelServiceTests
{
    private static readonly DateTime Dec10 = new(2026, 12, 10);
    private static readonly DateTime Dec12 = new(2026, 12, 12);
    private static readonly DateTime Dec11Noon = new(2026, 12, 11, 12, 0, 0);

    private static HotelService Laundry(bool isActive = true)
    {
        return new HotelService(4, "Giặt ủi theo kg", "Giặt ủi", 150_000m, isActive);
    }

    private static Booking CheckedInBooking()
    {
        Booking booking = CustomerTestData.NewBooking(CustomerTestData.NewRoom(), Dec10, Dec12, id: 7);
        booking.CheckIn(Dec10.AddHours(14));
        return booking;
    }

    // ---- the data of a service ----

    [Fact]
    public void Constructor_NameAndCategoryWithSpaces_AreTrimmed()
    {
        var service = new HotelService(1, "  Spa 60 phút ", " Spa ", 800_000m, true);

        Assert.Equal("Spa 60 phút", service.Name);
        Assert.Equal("Spa", service.Category);
    }

    [Theory]
    [InlineData("", "Spa", 800_000)]
    [InlineData("   ", "Spa", 800_000)]
    [InlineData("Spa 60 phút", "", 800_000)]
    [InlineData("Spa 60 phút", "Spa", 0)]
    [InlineData("Spa 60 phút", "Spa", -1)]
    public void Constructor_EmptyNameOrCategoryOrPriceNotPositive_ThrowsValidation(string name, string category, int price)
    {
        Assert.Throws<ValidationException>(() => new HotelService(1, name, category, price, true));
    }

    [Fact]
    public void EnsureNameUnique_NameTaken_ThrowsBusinessRule()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => Laundry().EnsureNameUnique(nameTaken: true));

        Assert.Equal("Tên dịch vụ Giặt ủi theo kg đã được dùng.", exception.Message);
    }

    [Fact]
    public void EnsureNameUnique_NameFree_DoesNotThrow()
    {
        Laundry().EnsureNameUnique(nameTaken: false);
    }

    // ---- recording a use ----

    [Fact]
    public void RecordUsage_GuestInTheHouse_CopiesPriceAndComputesTotal()
    {
        // Arrange: 3 kg at 150,000 = 450,000 (by hand).
        Booking booking = CheckedInBooking();

        // Act
        ServiceUsage usage = Laundry().RecordUsage(booking, 3, Dec11Noon, recordedById: 3);

        // Assert
        Assert.Equal(0, usage.Id);
        Assert.Equal(7, usage.BookingId);
        Assert.Equal(4, usage.ServiceId);
        Assert.Equal(3, usage.Quantity);
        Assert.Equal(150_000m, usage.UnitPrice);
        Assert.Equal(450_000m, usage.Total);
        Assert.Equal(Dec11Noon, usage.UsedAt);
        Assert.Equal(3, usage.RecordedById);
    }

    [Fact]
    public void RecordUsage_BookingStillReserved_ThrowsBusinessRule()
    {
        Booking booking = CustomerTestData.NewBooking(CustomerTestData.NewRoom(), Dec10, Dec12);

        var exception = Assert.Throws<BusinessRuleException>(() => Laundry().RecordUsage(booking, 1, Dec11Noon, 3));

        Assert.Equal("Chỉ ghi nhận dịch vụ cho khách đang ở khách sạn.", exception.Message);
    }

    [Fact]
    public void RecordUsage_GuestAlreadyLeft_ThrowsBusinessRule()
    {
        Booking booking = CheckedInBooking();
        booking.CheckOut(Dec11Noon);

        Assert.Throws<BusinessRuleException>(() => Laundry().RecordUsage(booking, 1, Dec11Noon, 3));
    }

    [Fact]
    public void RecordUsage_ServiceNoLongerOffered_ThrowsBusinessRule()
    {
        var exception = Assert.Throws<BusinessRuleException>(
            () => Laundry(isActive: false).RecordUsage(CheckedInBooking(), 1, Dec11Noon, 3));

        Assert.Equal("Dịch vụ Giặt ủi theo kg đã ngừng cung cấp.", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void RecordUsage_QuantityNotPositive_ThrowsValidation(int quantity)
    {
        Assert.Throws<ValidationException>(() => Laundry().RecordUsage(CheckedInBooking(), quantity, Dec11Noon, 3));
    }

    [Fact]
    public void RecordUsage_PriceChangesLater_KeepsThePriceOfTheEarlierUse()
    {
        // Arrange: used at 150,000, then the catalogue price goes up to 180,000.
        ServiceUsage first = Laundry().RecordUsage(CheckedInBooking(), 1, Dec11Noon, 3);
        var dearer = new HotelService(4, "Giặt ủi theo kg", "Giặt ủi", 180_000m, true);

        // Act
        ServiceUsage second = dearer.RecordUsage(CheckedInBooking(), 1, Dec11Noon, 3);

        // Assert
        Assert.Equal(150_000m, first.UnitPrice);
        Assert.Equal(180_000m, second.UnitPrice);
    }
}
