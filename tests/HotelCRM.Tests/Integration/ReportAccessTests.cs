using HotelCRM.BLL.Queries;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Staff;

namespace HotelCRM.Tests.Integration;

public class ReportAccessTests
{
    [Theory]
    [InlineData(EmployeeRole.Agent)]
    [InlineData(EmployeeRole.Receptionist)]
    public void Reports_OperationalStaff_AllThreeReportsAreDenied(EmployeeRole role)
    {
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unit = database.CreateUnitOfWork();
        var reports = new CustomerReportService(new CustomerReportQuery(unit), new CampaignRepository(unit));
        DashboardService dashboard = CreateDashboard(unit);
        Employee actor = CreateActor(role);

        Assert.Throws<AuthorizationException>(() => reports.GetTierReport(actor, null, null));
        Assert.Throws<AuthorizationException>(() => reports.GetCampaignReport(actor, null, null));
        Assert.Throws<AuthorizationException>(() => dashboard.GetDashboard(actor, null, null));
    }

    [Theory]
    [InlineData(EmployeeRole.Manager)]
    [InlineData(EmployeeRole.Administrator)]
    public void Reports_AuthorizedStaff_GetHandTableFiguresAcrossReports(EmployeeRole role)
    {
        using TestDatabase database = CustomerReportTestData.Create();
        using UnitOfWork unit = database.CreateUnitOfWork();
        var reports = new CustomerReportService(new CustomerReportQuery(unit), new CampaignRepository(unit));
        Employee actor = CreateActor(role);

        Assert.Equal(
            [
                new TierReportRow("Standard", 1, 0m, 0, 0),
                new TierReportRow("Silver", 1, 1600000m, 160, 0),
                new TierReportRow("Gold", 1, 6600000m, 660, 200),
                new TierReportRow("VIP", 0, 0m, 0, 0),
            ],
            reports.GetTierReport(actor, null, null));
        Assert.Equal([3, 2, 1], reports.GetCampaignReport(actor, null, null).Select(row => row.Id));
        CustomerDashboard dashboard = CreateDashboard(unit).GetDashboard(actor, null, null);
        Assert.Equal(4, dashboard.TotalStayCount);
        Assert.Equal(8200000m, dashboard.TotalSpent);
    }

    private static DashboardService CreateDashboard(UnitOfWork unit)
    {
        var stats = new CustomerCareStats(CustomerCareTestRows.NewTicketRepository(unit), new SurveyRepository(unit));
        return new DashboardService(new CustomerReportQuery(unit), stats);
    }

    private static Employee CreateActor(EmployeeRole role)
    {
        var department = new Department(1, "FO", "Front office");
        return role switch
        {
            EmployeeRole.Agent => new Agent(1, "Agent", "0900000001", "a@test.example", "agent", "hash", "salt", department),
            EmployeeRole.Receptionist => new Receptionist(2, "Reception", "0900000002", "r@test.example", "desk", "hash", "salt", department),
            EmployeeRole.Manager => new Manager(3, "Manager", "0900000003", "m@test.example", "manager", "hash", "salt", department),
            EmployeeRole.Administrator => new Administrator(4, "Admin", "0900000004", "admin@test.example", "admin", "hash", "salt", department),
            _ => throw new ArgumentOutOfRangeException(nameof(role)),
        };
    }
}
