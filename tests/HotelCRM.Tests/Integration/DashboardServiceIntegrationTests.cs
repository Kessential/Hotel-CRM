using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// TC2-13: report R5 against the hand table of <c>10-kiem-thu.md</c> section 5.3, with the real report query on
/// <see cref="CustomerReportTestData"/> and the ticket and survey figures of section 5.2 from
/// <see cref="FakeCustomerCareStats"/>.
/// </summary>
public class DashboardServiceIntegrationTests
{
    [Fact]
    [Trait("TC", "TC2-13")]
    public void GetDashboard_HandTableR5_RowsAndTotalLine()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        DashboardService service = NewService(unitOfWork);

        // Act
        CustomerDashboard dashboard = service.GetDashboard(Manager(), null, null);

        // Assert (5.3)
        Assert.Equal(
            [
                new DashboardRow(1, "Nguyễn Văn An", "Gold", 2, 6600000m, 3, 1, 4.30m),
                new DashboardRow(2, "Trần Thị Bình", "Silver", 2, 1600000m, 2, 2, 3.00m),
                new DashboardRow(3, "Lê Minh Chi", "Standard", 0, 0m, 0, 0, null),
            ],
            dashboard.Rows);
        Assert.Equal(4, dashboard.TotalStayCount);
        Assert.Equal(8200000m, dashboard.TotalSpent);
        Assert.Equal(5, dashboard.TotalTicketCount);
        Assert.Equal(3, dashboard.TotalComplaintCount);
        // (4.60 + 4.00 + 3.00) / 3 over the surveys; the mean of the two row figures would be 3.65.
        Assert.Equal(3.87m, Math.Round(dashboard.TotalSatisfaction!.Value, 2));
    }

    [Fact]
    public void GetDashboard_TierFilter_TotalLineCountsOnlyThoseCustomers()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        DashboardService service = NewService(unitOfWork);

        // Act
        CustomerDashboard dashboard = service.GetDashboard(Manager(), null, "Silver");

        // Assert: Bình alone; An's surveys and tickets are not in the total line.
        Assert.Equal([2], dashboard.Rows.Select(row => row.CustomerId));
        Assert.Equal(2, dashboard.TotalTicketCount);
        Assert.Equal(3.00m, dashboard.TotalSatisfaction);
    }

    [Fact]
    public void GetDashboard_Receptionist_Refused()
    {
        // Arrange
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        DashboardService service = NewService(unitOfWork);
        Employee receptionist = new Receptionist(
            1, "Lễ Tân", "0900000001", "letan@test.example", "letan", "hash", "salt", new Department(1, "FO", "Lễ tân"));

        // Act and assert
        Assert.Throws<AuthorizationException>(() => service.GetDashboard(receptionist, null, null));
    }

    // Section 5.2: ticket counts per customer and the average of each completed survey (B4 is still pending).
    private static DashboardService NewService(UnitOfWork unitOfWork)
    {
        var careStats = new FakeCustomerCareStats();
        careStats.SetTicketCounts(1, total: 3, complaints: 1);
        careStats.SetTicketCounts(2, total: 2, complaints: 2);
        careStats.SetSurveyAverage(1, 4.60m);
        careStats.SetSurveyAverage(2, 4.00m);
        careStats.SetSurveyAverage(6, 3.00m);
        return new DashboardService(new CustomerReportQuery(unitOfWork), careStats);
    }

    private static Employee Manager()
    {
        return new Manager(
            1, "Quản Lý", "0900000002", "quanly@test.example", "quanly", "hash", "salt", new Department(1, "FO", "Lễ tân"));
    }
}
