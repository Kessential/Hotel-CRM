using HotelCRM.BLL.Queries;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;

namespace HotelCRM.Tests.Integration;

/// <summary>R5 and L6 on the full demo seed, alongside the small hand table of TC2-13.</summary>
public class DashboardFullSeedTests
{
    // Independent seed totals. Each completed survey has five answers. Keep repeating means unrounded.
    private static readonly DashboardRow[] ExpectedRows =
    [
        new(1, "Trần Quốc Bảo", "VIP", 5, 115_000_000m, 2, 0, 65m / 15),
        new(2, "Kim Min-jun", "VIP", 5, 115_000_000m, 2, 1, 65m / 15),
        new(3, "Phạm Thị Hồng Nhung", "VIP", 5, 115_000_000m, 1, 0, 4.4m),
        new(4, "Đỗ Minh Khang", "Gold", 3, 47_500_000m, 2, 0, 4.6m),
        new(5, "Lê Thị Thu Trang", "Gold", 3, 45_000_000m, 3, 2, 3.4m),
        new(6, "Hoàng Đức Long", "Silver", 2, 12_500_000m, 1, 1, null),
        new(7, "Ngô Thanh Hương", "Standard", 1, 3_450_000m, 1, 1, null),
        new(8, "Takahashi Yuki", "Silver", 1, 15_000_000m, 1, 0, null),
        new(9, "Vũ Thị Lan", "Standard", 1, 1_600_000m, 0, 0, null),
        new(10, "Bùi Văn Tùng", "Gold", 3, 45_000_000m, 2, 1, 4m),
        new(11, "Đặng Thu Phương", "Gold", 2, 50_000_000m, 2, 0, 4m),
        new(12, "Nguyễn Văn An", "Standard", 2, 9_000_000m, 2, 0, 4.1m),
        new(13, "Phan Quang Huy", "Gold", 3, 45_000_000m, 2, 0, 4.6m),
        new(14, "Trịnh Bảo Ngọc", "Silver", 2, 10_950_000m, 1, 1, 4.6m),
        new(15, "Mai Xuân Trường", "Silver", 1, 12_500_000m, 1, 0, 4.6m),
        new(16, "Emma Laurent", "Silver", 2, 10_550_000m, 1, 0, 4.2m),
        new(17, "Lý Gia Hân", "Silver", 1, 10_000_000m, 1, 1, 4m),
        new(18, "Cao Thị Mỹ Linh", "Silver", 2, 12_400_000m, 3, 1, 3.7m),
        new(19, "Đinh Công Thành", "Silver", 1, 12_500_000m, 1, 0, null),
        new(20, "Tạ Minh Châu", "Standard", 1, 1_600_000m, 0, 0, 3.4m),
        new(21, "Hồ Ngọc Diệp", "Standard", 1, 2_300_000m, 1, 1, 4.4m),
        new(22, "Lương Văn Phúc", "Standard", 1, 3_450_000m, 1, 0, 4.8m),
        new(23, "Kiều Thị Thảo", "Standard", 2, 9_000_000m, 3, 1, 3.9m),
        new(24, "John Miller", "Standard", 1, 3_750_000m, 1, 1, null),
        new(25, "Phùng Anh Tuấn", "Standard", 1, 1_600_000m, 1, 0, 3.8m),
        new(26, "Dương Thị Kim Oanh", "Standard", 1, 2_500_000m, 1, 1, 3.4m),
        new(27, "Châu Gia Bảo", "Standard", 0, 0m, 2, 0, null),
        new(28, "Võ Thị Thanh Tâm", "Standard", 0, 0m, 0, 0, null),
        new(29, "Nguyễn Hữu Nghĩa", "Standard", 0, 0m, 1, 1, null),
        new(30, "Lâm Quỳnh Như", "Standard", 0, 0m, 0, 0, null),
    ];

    [Theory]
    [InlineData(1)] // Administrator
    [InlineData(2)] // Manager
    public void GetDashboard_FullSeed_ReturnsAllCustomersAndSurveyWeightedTotal(int employeeId)
    {
        CustomerDashboard dashboard = ReadDashboard(employeeId, null, null);

        Assert.Equal(ExpectedRows, dashboard.Rows);
        AssertTotals(dashboard, 53, 712_150_000m, 40, 14, 732m / 175);
    }

    [Theory]
    [InlineData("Standard", 12, 38_250_000, 14, 6, 179, 9)]
    [InlineData("Silver", 12, 96_400_000, 10, 4, 145, 7)]
    [InlineData("Gold", 14, 232_500_000, 11, 3, 212, 10)]
    [InlineData("VIP", 15, 345_000_000, 5, 1, 196, 9)]
    public void GetDashboard_Tier_ReturnsOnlyMatchingCustomersAndCareFigures(
        string tier, int stays, int spent, int tickets, int complaints, int scoreSum, int surveys)
    {
        CustomerDashboard dashboard = ReadDashboard(2, null, tier);

        Assert.Equal(ExpectedRows.Where(row => row.TierName == tier), dashboard.Rows);
        AssertTotals(dashboard, stays, spent, tickets, complaints, (decimal)scoreSum / (5 * surveys));
    }

    [Fact]
    public void GetDashboard_SharedName_IncludesCustomerWithoutStays()
    {
        CustomerDashboard dashboard = ReadDashboard(2, "Châu", null);

        Assert.Equal([ExpectedRows[19], ExpectedRows[26]], dashboard.Rows);
        AssertTotals(dashboard, 1, 1_600_000m, 2, 0, 3.4m);
    }

    [Fact]
    public void GetDashboard_PhoneWithoutCompletedSurvey_LeavesSatisfactionEmpty()
    {
        CustomerDashboard dashboard = ReadDashboard(2, "0912873364", null);

        Assert.Equal(ExpectedRows[5], Assert.Single(dashboard.Rows));
        AssertTotals(dashboard, 2, 12_500_000m, 1, 1, null);
    }

    [Fact]
    public void GetDashboard_EmailDomain_RestrictsBothCareQueries()
    {
        CustomerDashboard dashboard = ReadDashboard(2, "gmail.com", null);

        Assert.Equal(ExpectedRows.Where(row => row.CustomerId is not (2 or 3 or 6 or 8 or 16)), dashboard.Rows);
        AssertTotals(dashboard, 38, 444_100_000m, 34, 12, 559m / 135);
    }

    [Fact]
    public void GetDashboard_EmailAndTier_ReturnsIntersection()
    {
        CustomerDashboard dashboard = ReadDashboard(2, "gmail.com", "VIP");

        Assert.Equal(ExpectedRows[0], Assert.Single(dashboard.Rows));
        AssertTotals(dashboard, 5, 115_000_000m, 2, 0, 65m / 15);
    }

    [Fact]
    public void GetDashboard_NoMatch_ReturnsEmptyRowsAndZeroCounts()
    {
        CustomerDashboard dashboard = ReadDashboard(2, "Châu", "VIP");

        Assert.Empty(dashboard.Rows);
        AssertTotals(dashboard, 0, 0m, 0, 0, null);
    }

    [Fact]
    public void GetSurveyAverages_CheckedOutBookings_ReturnsOnlyCompletedSurveyBookingIds()
    {
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var bookings = new CustomerReportQuery(unitOfWork).GetCheckedOutBookings();
        var stats = NewStats(unitOfWork);

        var averages = stats.GetSurveyAverages(bookings.Select(b => b.BookingId).ToArray());

        Assert.Equal(53, bookings.Count);
        Assert.Equal(
            [14, 15, 16, 17, 18, 20, 21, 22, 23, 24, 25, 27, 28, 29, 30, 32, 33, 34, 35, 36,
             37, 38, 39, 40, 42, 43, 44, 45, 46, 48, 49, 50, 51, 52, 53],
            averages.Keys.Order());
    }

    [Theory]
    [InlineData(3)] // Receptionist
    [InlineData(4)] // Agent
    public void GetDashboard_EmployeeWithoutReportPermission_Refused(int employeeId)
    {
        Assert.Throws<AuthorizationException>(() => ReadDashboard(employeeId, null, null));
    }

    private static CustomerDashboard ReadDashboard(int employeeId, string? keyword, string? tier)
    {
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        Employee? actor = new EmployeeRepository(unitOfWork).FindById(employeeId);
        Assert.NotNull(actor);
        var service = new DashboardService(new CustomerReportQuery(unitOfWork), NewStats(unitOfWork));
        return service.GetDashboard(actor, keyword, tier);
    }

    private static CustomerCareStats NewStats(UnitOfWork unitOfWork)
    {
        // The aggregate query never restores individual tickets.
        var tickets = new TicketRepository(unitOfWork, (_, _) => throw new NotSupportedException());
        return new CustomerCareStats(tickets, new SurveyRepository(unitOfWork));
    }

    private static void AssertTotals(
        CustomerDashboard dashboard, int stays, decimal spent, int tickets, int complaints, decimal? satisfaction)
    {
        Assert.Equal(stays, dashboard.TotalStayCount);
        Assert.Equal(spent, dashboard.TotalSpent);
        Assert.Equal(tickets, dashboard.TotalTicketCount);
        Assert.Equal(complaints, dashboard.TotalComplaintCount);
        Assert.Equal(satisfaction, dashboard.TotalSatisfaction);
    }
}
