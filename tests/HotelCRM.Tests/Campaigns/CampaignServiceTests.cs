using HotelCRM.BLL.Segments;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Customers;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Campaigns;

/// <summary>TC2-09 (service part) and short checks of <see cref="CampaignService"/>, on fakes only.</summary>
public class CampaignServiceTests
{
    private const int ReceptionistId = 3;

    private readonly FakeCampaignRepository _campaigns = new();
    private readonly FakeCustomerRepository _customers = new();
    private readonly FakeTicketQuery _tickets = new();
    private readonly FakeEmployeeDirectory _employees = new();

    // ---- TC2-09: consent and open complaints (Q11, L4) ----

    [Fact]
    [Trait("TC", "TC2-09")]
    public void PreviewTargets_OneWithoutConsentAndOneComplaining_ShowsTheTwoOthers()
    {
        // Arrange
        AddFourVipCustomers();
        _customers.SegmentSources.Add(Source(5, new StandardTier(), consent: true));
        _tickets.AddOpenComplaintFor(2);

        // Act
        CampaignPreview preview = NewService().PreviewTargets(Manager(), "VIP", new DateTime(2026, 12, 1));

        // Assert
        Assert.Equal([3, 4], preview.Customers.Select(c => c.CustomerId));
        Assert.Equal(1, preview.WithoutConsentCount);
        Assert.Equal(1, preview.OpenComplaintCount);
    }

    [Fact]
    [Trait("TC", "TC2-09")]
    public void Create_NobodyEligible_ThrowsBusinessRuleAndSavesNothing()
    {
        _customers.SegmentSources.Add(Source(1, new VipTier(), consent: false));

        Assert.Throws<BusinessRuleException>(() => NewService().Create(Manager(), Draft(), [1]));

        Assert.Empty(_campaigns.Added);
    }

    // ---- saving (UC10 step A4, flow A4a) ----

    [Fact]
    public void Create_CustomersWhoLostEligibility_AreLeftOutWithTheReason()
    {
        // Arrange: all four were previewed; 1 has withdrawn consent, 2 has opened a complaint, 5 is no VIP.
        AddFourVipCustomers();
        _customers.SegmentSources.Add(Source(5, new StandardTier(), consent: true));
        _tickets.AddOpenComplaintFor(2);

        // Act
        CampaignCreated result = NewService().Create(Manager(), Draft(), [1, 2, 3, 4, 5]);

        // Assert
        Assert.Equal(101, result.Id);
        Assert.Equal(2, result.TargetCount);
        Assert.Equal([3, 4], Assert.Single(_campaigns.Added).Targets.Select(t => t.CustomerId));
        Assert.Equal(
            [(1, CampaignExclusion.NoConsent), (2, CampaignExclusion.OpenComplaint), (5, CampaignExclusion.NotInSegment)],
            result.Excluded.Select(e => (e.CustomerId, e.Reason)));
    }

    [Fact]
    public void Create_SameCustomerTwice_AddsThemOnceWithChannelAndClockTime()
    {
        AddFourVipCustomers();

        NewService().Create(Manager(), Draft(), [3, 3]);

        CampaignTarget target = Assert.Single(Assert.Single(_campaigns.Added).Targets);
        Assert.Equal(ContactChannel.Email, target.Channel);
        Assert.Equal(CustomerTestData.Now, target.SentAt);
    }

    [Fact]
    public void Create_UnknownSegment_ThrowsBusinessRuleNamingIt()
    {
        var error = Assert.Throws<BusinessRuleException>(
            () => NewService().Create(Manager(), Draft() with { SegmentCode = "NEW" }, [3]));

        Assert.Equal("Không tìm thấy phân khúc NEW.", error.Message);
    }

    [Fact]
    public void Create_ByReceptionist_ThrowsAuthorizationAndSavesNothing()
    {
        AddFourVipCustomers();

        Assert.Throws<AuthorizationException>(() => NewService().Create(Receptionist(), Draft(), [3]));

        Assert.Empty(_campaigns.Added);
    }

    // ---- answers (UC10 flow B) ----

    [Fact]
    public void RecordResponse_ByReceptionistOnLastDay_SavesAnswerWithActor()
    {
        _campaigns.Put(RunningCampaign(endDate: new DateTime(2026, 11, 16)));

        NewService().RecordResponse(Receptionist(), 7, 3, CampaignResponse.Booked);

        (int campaignId, CampaignTarget target) = Assert.Single(_campaigns.Responses);
        Assert.Equal(7, campaignId);
        Assert.Equal(CampaignResponse.Booked, target.Response);
        Assert.Equal(ReceptionistId, target.RecordedById);
        Assert.Equal(CustomerTestData.Now, target.RespondedAt);
    }

    [Fact]
    public void RecordResponse_DayAfterEnd_ThrowsBusinessRuleAndSavesNothing()
    {
        _campaigns.Put(RunningCampaign(endDate: new DateTime(2026, 11, 15)));

        Assert.Throws<BusinessRuleException>(
            () => NewService().RecordResponse(Receptionist(), 7, 3, CampaignResponse.Booked));

        Assert.Empty(_campaigns.Responses);
    }

    // ---- detail ----

    [Fact]
    public void GetDetail_AnsweredAndUnanswered_AsksNamesOnce()
    {
        _campaigns.Put(RunningCampaign(endDate: new DateTime(2026, 11, 30)));
        _campaigns.TargetRows.Add(TargetRow(1, ReceptionistId));
        _campaigns.TargetRows.Add(TargetRow(2, ReceptionistId));
        _campaigns.TargetRows.Add(TargetRow(3, recordedById: null));
        _employees.Names[ReceptionistId] = "Phạm Thu Lan";

        CampaignDetail detail = NewService().GetDetail(7);

        Assert.Equal([ReceptionistId], Assert.Single(_employees.Requests));
        Assert.Equal(["Phạm Thu Lan", "Phạm Thu Lan", null], detail.Targets.Select(t => t.RecordedByName));
    }

    private CampaignService NewService()
    {
        ISegmentStrategy[] segments = [new VipSegment(), new BirthdayMonthSegment()];
        return new CampaignService(
            segments, _campaigns, _customers, _tickets, _employees,
            new FakeUnitOfWork(), new FixedClock(CustomerTestData.Now));
    }

    // Customer 1 gave no consent; 2, 3 and 4 did.
    private void AddFourVipCustomers()
    {
        _customers.SegmentSources.Add(Source(1, new VipTier(), consent: false));
        _customers.SegmentSources.Add(Source(2, new VipTier(), consent: true));
        _customers.SegmentSources.Add(Source(3, new VipTier(), consent: true));
        _customers.SegmentSources.Add(Source(4, new VipTier(), consent: true));
    }

    private static CustomerSegmentSource Source(int id, MembershipTier tier, bool consent)
    {
        return new CustomerSegmentSource(id, $"Khách {id}", tier, null, consent, []);
    }

    private static CampaignDraft Draft()
    {
        return new CampaignDraft(
            "Tri ân cuối năm", "Giảm 10% giá phòng.", new DateTime(2026, 12, 1), new DateTime(2026, 12, 31),
            "VIP", ContactChannel.Email);
    }

    // Campaign 7 with customer 3 on its list.
    private static Campaign RunningCampaign(DateTime endDate)
    {
        var campaign = new Campaign(
            7, "Tri ân cuối năm", "VIP", "Giảm 10% giá phòng.", new DateTime(2026, 11, 1), endDate, 2,
            new DateTime(2026, 11, 1));
        campaign.AddTarget(3, true, false, ContactChannel.Phone, new DateTime(2026, 11, 1));
        return campaign;
    }

    private static CampaignTargetRow TargetRow(int customerId, int? recordedById)
    {
        DateTime? respondedAt = recordedById is null ? null : CustomerTestData.Now;
        CampaignResponse? response = recordedById is null ? null : CampaignResponse.Interested;
        return new CampaignTargetRow(
            customerId, $"Khách {customerId}", "0901000009", ContactChannel.Email, CustomerTestData.Now,
            response, respondedAt, recordedById);
    }

    private static Employee Manager()
    {
        return new Manager(2, "Trần Thị Mai", "0901000002", "mai@hotel.example", "quanly", "hash", "salt", Office());
    }

    private static Employee Receptionist()
    {
        return new Receptionist(
            ReceptionistId, "Phạm Thu Lan", "0901000003", "lan@hotel.example", "letan", "hash", "salt", Office());
    }

    private static Department Office()
    {
        return new Department(1, "GUEST", "Quan hệ khách hàng");
    }
}
