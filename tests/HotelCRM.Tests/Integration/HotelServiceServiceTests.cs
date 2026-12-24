using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of <see cref="HotelServiceService"/> on the seeded temporary database (module 3 of the hotel services
/// work); not one of the four integration cases of PLAN 5.8. Expected rows are read by hand from seed.sql: 9 services
/// (2 "Giặt khô" 60,000; 9 "Tour trong ngày" no longer offered); booking 58 is checked in (1,710,000 of services),
/// booking 56 is checked out.
/// </summary>
public class HotelServiceServiceTests
{
    // Seed accounts "admin", "quanly", "letan" and "an".
    private const int AdminId = 1;
    private const int ManagerId = 2;
    private const int ReceptionistId = 3;
    private const int AgentId = 4;

    private static readonly DateTime Now = new(2026, 12, 5, 9, 0, 0);

    [Fact]
    public void SaveService_AdminAddsNew_StoredWithItsFields()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act
        int id = service.SaveService(Account(unitOfWork, AdminId), null, " Thuê xe đạp ", "Đưa đón", 30_000m, true);

        // Assert
        HotelService saved = new HotelServiceRepository(unitOfWork).FindById(id)!;
        Assert.Equal(10, id);
        Assert.Equal("Thuê xe đạp", saved.Name);
        Assert.Equal(30_000m, saved.Price);
    }

    [Fact]
    public void SaveService_KeepsItsOwnNameWhenEditing_NewPriceStored()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act: the service keeps its own name, which must not count as taken.
        service.SaveService(Account(unitOfWork, AdminId), 5, "Ăn sáng buffet", "Ăn uống", 200_000m, true);

        // Assert: the new price is stored; the usage already recorded keeps 180,000.
        var repository = new HotelServiceRepository(unitOfWork);
        Assert.Equal(200_000m, repository.FindById(5)!.Price);
        Assert.Equal(180_000m, repository.GetUsagesByBooking(58).Single(row => row.ServiceId == 5).UnitPrice);
    }

    [Fact]
    public void SaveService_NameOfAnotherService_Refused()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act
        var thrown = Assert.Throws<BusinessRuleException>(
            () => service.SaveService(Account(unitOfWork, AdminId), 4, "massage 60 phút", "Spa", 250_000m, true));

        // Assert
        Assert.Equal("Tên dịch vụ massage 60 phút đã được dùng.", thrown.Message);
        Assert.Equal("Xông hơi", new HotelServiceRepository(unitOfWork).FindById(4)!.Name);
    }

    [Fact]
    public void SaveService_Manager_NotAllowed()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act and assert
        Assert.Throws<AuthorizationException>(
            () => service.SaveService(Account(unitOfWork, ManagerId), null, "Thuê xe đạp", "Đưa đón", 30_000m, true));
        Assert.Equal(9, new HotelServiceRepository(unitOfWork).GetAll().Count);
    }

    [Fact]
    public void SaveService_UnknownId_Refused()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act
        var thrown = Assert.Throws<BusinessRuleException>(
            () => service.SaveService(Account(unitOfWork, AdminId), 99, "Thuê xe đạp", "Đưa đón", 30_000m, true));

        // Assert
        Assert.Equal("Không tìm thấy dịch vụ 99.", thrown.Message);
    }

    [Fact]
    public void RecordUsage_StaleTabRejected_FreshFormAllowsSameService()
    {
        using var database = new TestDatabase();
        using UnitOfWork first = database.CreateUnitOfWork();
        using UnitOfWork second = database.CreateUnitOfWork();
        var actor = Account(first, ReceptionistId);
        var otherTab = NewService(second);
        int original = otherTab.GetUsages(58).Count;

        NewService(first).RecordUsage(actor, 58, 2, 2, original);
        var refusal = Assert.Throws<BusinessRuleException>(() => otherTab.RecordUsage(actor, 58, 2, 2, original));
        Assert.Contains("Đóng hộp thoại, kiểm tra danh sách", refusal.Message);

        using UnitOfWork read = database.CreateUnitOfWork();
        var saved = NewService(read).GetUsages(58);
        Assert.Equal(original + 1, saved.Count);
        Assert.Equal(1_830_000m, saved.Sum(row => row.Total));

        otherTab.RecordUsage(actor, 58, 2, 2, saved.Count);
        var refreshed = NewService(read).GetUsages(58);
        Assert.Equal(original + 2, refreshed.Count);
        Assert.Equal(1_950_000m, refreshed.Sum(row => row.Total));
    }

    [Fact]
    public void RecordUsage_ReceptionistForGuestInTheHouse_StoresUsageAtCurrentPriceAndClockTime()
    {
        // Arrange: 2 x 60,000 = 120,000 added to the 1,710,000 of booking 58.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act
        int id = service.RecordUsage(Account(unitOfWork, ReceptionistId), 58, 2, 2, expectedUsageCount: 3);

        // Assert
        IReadOnlyList<ServiceUsageRow> usages = service.GetUsages(58);
        Assert.Equal(11, id);
        Assert.Equal(4, usages.Count);
        ServiceUsageRow added = usages.Single(row => row.Id == id);
        Assert.Equal(60_000m, added.UnitPrice);
        Assert.Equal(Now, added.UsedAt);
        Assert.Equal(1_830_000m, usages.Sum(row => row.Total));
    }

    [Fact]
    public void RecordUsage_GuestAlreadyCheckedOut_RefusedAndNothingStored()
    {
        // Arrange: booking 56 is checked out and has 1 usage.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act
        var thrown = Assert.Throws<BusinessRuleException>(
            () => service.RecordUsage(Account(unitOfWork, ReceptionistId), 56, 1, 1, expectedUsageCount: 1));

        // Assert
        Assert.Equal("Chỉ ghi nhận dịch vụ cho khách đang ở khách sạn.", thrown.Message);
        Assert.Single(service.GetUsages(56));
    }

    [Fact]
    public void RecordUsage_ServiceNoLongerOffered_Refused()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act
        var thrown = Assert.Throws<BusinessRuleException>(
            () => service.RecordUsage(Account(unitOfWork, ReceptionistId), 58, 9, 1, expectedUsageCount: 3));

        // Assert
        Assert.Equal("Dịch vụ Tour trong ngày đã ngừng cung cấp.", thrown.Message);
        Assert.Equal(3, service.GetUsages(58).Count);
    }

    [Fact]
    public void RecordUsage_Agent_NotAllowed()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act and assert
        Assert.Throws<AuthorizationException>(() => service.RecordUsage(Account(unitOfWork, AgentId), 58, 2, 1, expectedUsageCount: 3));
        Assert.Equal(3, service.GetUsages(58).Count);
    }

    [Fact]
    public void RecordUsage_UnknownBooking_Refused()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act
        var thrown = Assert.Throws<BusinessRuleException>(
            () => service.RecordUsage(Account(unitOfWork, ReceptionistId), 999, 2, 1, expectedUsageCount: 0));

        // Assert
        Assert.Equal("Không tìm thấy đặt phòng 999.", thrown.Message);
    }

    [Fact]
    public void RecordUsage_QuantityZero_RefusedAndNothingStored()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        HotelServiceService service = NewService(unitOfWork);

        // Act and assert
        Assert.Throws<ValidationException>(() => service.RecordUsage(Account(unitOfWork, ReceptionistId), 58, 2, 0, expectedUsageCount: 3));
        Assert.Equal(3, service.GetUsages(58).Count);
    }

    private static HotelServiceService NewService(UnitOfWork unitOfWork)
    {
        return new HotelServiceService(
            new HotelServiceRepository(unitOfWork),
            new BookingRepository(unitOfWork),
            unitOfWork,
            new FixedClock(Now));
    }

    private static Employee Account(UnitOfWork unitOfWork, int employeeId)
    {
        return new EmployeeRepository(unitOfWork).FindById(employeeId)!;
    }
}
