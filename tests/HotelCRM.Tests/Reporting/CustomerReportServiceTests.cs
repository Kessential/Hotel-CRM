using HotelCRM.BLL.Services;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Reporting;

/// <summary>
/// Short checks of <see cref="CustomerReportService"/> on fakes only. The figures of R3 and R4 are checked against the
/// hand tables in <c>CustomerReportQueryTests</c>.
/// </summary>
public class CustomerReportServiceTests
{
    private static readonly DateTime From = new(2026, 11, 1);
    private static readonly DateTime To = new(2026, 11, 22);

    private readonly FakeCustomerReportQuery _customerReports = new();
    private readonly FakeCampaignRepository _campaigns = new();

    [Fact]
    public void Reports_Receptionist_RefusedBeforeAnythingIsRead()
    {
        CustomerReportService service = NewService();
        Employee receptionist = new Receptionist(
            3, "Phạm Thu Lan", "0901000003", "lan@hotel.example", "letan", "hash", "salt", Office());

        Assert.Throws<AuthorizationException>(() => service.GetTierReport(receptionist, From, To));
        Assert.Throws<AuthorizationException>(() => service.GetCampaignReport(receptionist, From, To));

        Assert.Empty(_customerReports.TierRanges);
        Assert.Empty(_campaigns.ReportRanges);
    }

    [Fact]
    public void Reports_Manager_GetsTheRowsOfTheAskedRange()
    {
        // Arrange
        var tier = new TierReportRow("Gold", 1, 3000000m, 300, 200);
        var campaign = new CampaignReportRow(
            2, "Tri ân VIP", "VIP", new DateTime(2026, 11, 20), new DateTime(2026, 12, 20), 1, 1, 0, 0);
        _customerReports.TierRows.Add(tier);
        _campaigns.ReportRows.Add(campaign);
        CustomerReportService service = NewService();
        Employee manager = new Manager(
            2, "Trần Thị Mai", "0901000002", "mai@hotel.example", "quanly", "hash", "salt", Office());

        // Act
        IReadOnlyList<TierReportRow> tiers = service.GetTierReport(manager, From, To);
        IReadOnlyList<CampaignReportRow> campaigns = service.GetCampaignReport(manager, From, null);

        // Assert
        Assert.Equal([tier], tiers);
        Assert.Equal([campaign], campaigns);
        Assert.Equal([(From, To)], _customerReports.TierRanges);
        Assert.Equal([(From, null)], _campaigns.ReportRanges);
    }

    private CustomerReportService NewService()
    {
        return new CustomerReportService(_customerReports, _campaigns);
    }

    private static Department Office()
    {
        return new Department(1, "GUEST", "Quan hệ khách hàng");
    }
}
