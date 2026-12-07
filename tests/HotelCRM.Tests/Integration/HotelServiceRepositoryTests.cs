using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="HotelServiceRepository"/> on the seeded temporary database (module 3 of the hotel services
/// work); not one of the four integration cases of PLAN 5.8. Expected rows are read by hand from seed.sql: 9 services
/// (9 no longer offered); booking 58 has 3 usages: 2 x 600,000 + 2 x 180,000 + 3 x 50,000 = 1,710,000.
/// </summary>
public class HotelServiceRepositoryTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 9, 0, 0);

    [Fact]
    public void GetAll_Seed_NineServicesInTheOrderAddedWithOnlyTheLastInactive()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new HotelServiceRepository(unitOfWork);

        // Act
        IReadOnlyList<HotelService> services = repository.GetAll();

        // Assert
        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8, 9], services.Select(service => service.Id));
        Assert.Equal(["Giặt ủi", "Spa", "Ăn uống", "Đưa đón"], services.Select(service => service.Category).Distinct());
        Assert.Equal([9], services.Where(service => !service.IsActive).Select(service => service.Id));
        Assert.Equal(600_000m, services.Single(service => service.Name == "Massage 60 phút").Price);
    }

    [Fact]
    public void FindById_ExistingAndMissing_ReturnsTheServiceOrNull()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new HotelServiceRepository(unitOfWork);

        // Act
        HotelService? found = repository.FindById(7);

        // Assert
        Assert.NotNull(found);
        Assert.Equal("Đón sân bay", found.Name);
        Assert.Equal("Đưa đón", found.Category);
        Assert.Equal(400_000m, found.Price);
        Assert.Null(repository.FindById(99));
    }

    [Fact]
    public void Add_NewService_GetsTheNextIdAndReadsBack()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new HotelServiceRepository(unitOfWork);

        // Act
        int id = repository.Add(new HotelService(0, "Thuê xe đạp", "Đưa đón", 30_000m, true));
        HotelService? saved = repository.FindById(id);

        // Assert
        Assert.Equal(10, id);
        Assert.NotNull(saved);
        Assert.Equal("Thuê xe đạp", saved.Name);
        Assert.Equal(30_000m, saved.Price);
        Assert.True(saved.IsActive);
    }

    [Fact]
    public void Add_NameAlreadyUsed_UniqueColumnStopsItAsDataAccessException()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new HotelServiceRepository(unitOfWork);

        // Act
        var exception = Assert.Throws<DataAccessException>(
            () => repository.Add(new HotelService(0, "Xông hơi", "Spa", 100_000m, true)));

        // Assert
        Assert.Equal("Không lưu được dịch vụ \"Xông hơi\".", exception.Message);
    }

    [Fact]
    public void Update_NewPriceAndSwitchedOff_ReadBackButOldUsagesKeepTheirPrice()
    {
        // Arrange: service 3 (Massage 60 phút) is used in booking 58 at 600,000.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new HotelServiceRepository(unitOfWork);

        // Act
        repository.Update(new HotelService(3, "Massage 60 phút", "Spa", 700_000m, false));
        HotelService saved = repository.FindById(3)!;
        IReadOnlyList<ServiceUsageRow> usages = repository.GetUsagesByBooking(58);

        // Assert
        Assert.Equal(700_000m, saved.Price);
        Assert.False(saved.IsActive);
        Assert.Equal(600_000m, usages.Single(row => row.ServiceId == 3).UnitPrice);
        Assert.Equal(1_710_000m, usages.Sum(row => row.Total));
    }

    [Fact]
    public void GetUsagesByBooking_Booking58_ThreeLinesInTimeOrderWithNamesAndTotals()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new HotelServiceRepository(unitOfWork);

        // Act
        IReadOnlyList<ServiceUsageRow> usages = repository.GetUsagesByBooking(58);

        // Assert
        Assert.Equal(["Massage 60 phút", "Ăn sáng buffet", "Giặt ủi theo kg"], usages.Select(row => row.ServiceName));
        Assert.Equal(["Spa", "Ăn uống", "Giặt ủi"], usages.Select(row => row.Category));
        Assert.Equal([1_200_000m, 360_000m, 150_000m], usages.Select(row => row.Total));
        Assert.Equal(new DateTime(2026, 12, 1, 16, 30, 0), usages[0].UsedAt);
        Assert.Equal(1_710_000m, usages.Sum(row => row.Total));
    }

    [Fact]
    public void GetUsagesByBooking_StayWithNoService_ReturnsEmpty()
    {
        // Arrange: booking 1 is an old stay with no usage.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<ServiceUsageRow> usages = new HotelServiceRepository(unitOfWork).GetUsagesByBooking(1);

        // Assert
        Assert.Empty(usages);
    }

    [Fact]
    public void AddUsage_RecordedUse_GetsTheNextIdAndAppearsLast()
    {
        // Arrange: booking 59 is checked in; it has 2 usages (Đón sân bay, Ăn sáng buffet).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new HotelServiceRepository(unitOfWork);
        Booking booking = new BookingRepository(unitOfWork).FindById(59)!;
        ServiceUsage usage = repository.FindById(2)!.RecordUsage(booking, 4, Now, recordedById: 3);

        // Act
        int id = repository.AddUsage(usage);
        IReadOnlyList<ServiceUsageRow> usages = repository.GetUsagesByBooking(59);

        // Assert: 4 x 60,000 = 240,000 on the first of the new service.
        Assert.Equal(11, id);
        Assert.Equal(3, usages.Count);
        ServiceUsageRow last = usages[^1];
        Assert.Equal(11, last.Id);
        Assert.Equal("Giặt khô (mỗi món)", last.ServiceName);
        Assert.Equal(240_000m, last.Total);
        Assert.Equal(Now, last.UsedAt);
    }

    [Fact]
    public void AddUsage_BookingThatDoesNotExist_ForeignKeyStopsItAsDataAccessException()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new HotelServiceRepository(unitOfWork);
        var usage = new ServiceUsage(0, bookingId: 999, serviceId: 1, quantity: 1, unitPrice: 50_000m, Now, recordedById: 3);

        // Act and assert
        Assert.Throws<DataAccessException>(() => repository.AddUsage(usage));
    }
}
