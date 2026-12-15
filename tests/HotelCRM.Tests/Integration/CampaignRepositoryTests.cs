using HotelCRM.BLL.Segments;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="CampaignRepository"/> and <see cref="CustomerRepository.GetSegmentSources"/> on the seeded
/// temporary database (P3, TV2); not one of the four integration cases of PLAN 5.8. Seed: campaign 1 BIRTHDAY
/// (6 targets, 5 answers), 2 LAPSED (2 targets, 1 answer), 3 VIP (3 targets, 2 answers).
/// </summary>
public class CampaignRepositoryTests
{
    private static readonly DateTime Now = new(2026, 12, 4, 9, 0, 0);

    [Fact]
    public void GetAll_Seed_LatestStartFirstWithTargetAndAnswerCounts()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CampaignRepository(unitOfWork);

        // Act
        IReadOnlyList<CampaignRow> rows = repository.GetAll();

        // Assert
        Assert.Equal([3, 2, 1], rows.Select(row => row.Id));
        Assert.Equal([3, 2, 6], rows.Select(row => row.TargetCount));
        Assert.Equal([2, 1, 5], rows.Select(row => row.ResponseCount));
        Assert.Equal(new DateTime(2026, 10, 31), rows[2].EndDate);
        Assert.True(rows[2].IsEnded(Now));
        Assert.False(rows[0].IsEnded(Now));
    }

    [Fact]
    public void FindById_EndedCampaign_RestoresWholeListWithAnswers()
    {
        // Arrange: campaign 1 ended on 31/10; customer 29 never answered, 5 answered Booked on 29/09 (employee 4).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CampaignRepository(unitOfWork);

        // Act
        Campaign? campaign = repository.FindById(1);

        // Assert
        Assert.NotNull(campaign);
        Assert.Equal("BIRTHDAY", campaign.SegmentCode);
        Assert.Equal(new DateTime(2026, 10, 1), campaign.StartDate);
        Assert.Equal([5, 14, 17, 20, 25, 29], campaign.Targets.Select(target => target.CustomerId));
        Assert.Equal(5m / 6m, campaign.ResponseRate);
        CampaignTarget first = campaign.Targets[0];
        Assert.Equal(CampaignResponse.Booked, first.Response);
        Assert.Equal(new DateTime(2026, 9, 29, 9, 15, 0), first.RespondedAt);
        Assert.Equal(4, first.RecordedById);
        Assert.Equal(ContactChannel.Email, first.Channel);
        CampaignTarget silent = campaign.Targets[5];
        Assert.Null(silent.Response);
        Assert.Null(silent.RespondedAt);
        Assert.Null(silent.RecordedById);
    }

    [Fact]
    public void GetTargets_VipCampaign_ByNameWithPhone()
    {
        // Arrange: campaign 3 targets 1 Trần Quốc Bảo, 2 Kim Min-jun, 3 Phạm Thị Hồng Nhung.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CampaignRepository(unitOfWork);

        // Act
        IReadOnlyList<CampaignTargetRow> rows = repository.GetTargets(3);

        // Assert
        Assert.Equal([2, 3, 1], rows.Select(row => row.CustomerId));
        Assert.Equal("0918236547", rows[0].Phone);
        Assert.Equal(CampaignResponse.Interested, rows[0].Response);
        Assert.Null(rows[1].Response);
    }

    [Fact]
    public void Add_CampaignWithTwoTargets_SavedWithItsList()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CampaignRepository(unitOfWork);
        Campaign campaign = NewCampaign();
        campaign.AddTarget(3, true, false, ContactChannel.Email, Now);
        campaign.AddTarget(15, true, false, ContactChannel.Phone, Now);

        // Act
        int id = repository.Add(campaign);
        Campaign? saved = repository.FindById(id);

        // Assert
        Assert.Equal(4, id);
        Assert.NotNull(saved);
        Assert.Equal("Quà sinh nhật tháng 12", saved.Name);
        Assert.Equal(new DateTime(2026, 12, 31), saved.EndDate);
        Assert.Equal([3, 15], saved.Targets.Select(target => target.CustomerId));
        Assert.Equal(ContactChannel.Phone, saved.Targets[1].Channel);
        Assert.Equal(Now, saved.Targets[1].SentAt);
    }

    [Fact]
    public void Add_OneTargetCannotBeWritten_NothingIsSaved()
    {
        // Arrange: customer 999 does not exist, so the second target breaks a foreign key.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CampaignRepository(unitOfWork);
        Campaign campaign = NewCampaign();
        campaign.AddTarget(3, true, false, ContactChannel.Email, Now);
        campaign.AddTarget(999, true, false, ContactChannel.Email, Now);

        // Act
        var exception = Assert.Throws<DataAccessException>(() => repository.Add(campaign));

        // Assert: the campaign row written before the failure was rolled back with it.
        Assert.Equal("Không lưu được khách 999 vào chương trình chăm sóc.", exception.Message);
        Assert.Equal(3, repository.GetAll().Count);
        Assert.Null(repository.FindById(4));
    }

    [Fact]
    public void SaveResponse_TargetWithoutAnswer_ReadBackAndCounted()
    {
        // Arrange: customer 8 has not answered campaign 2 (runs to 15/12).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CampaignRepository(unitOfWork);
        Campaign campaign = repository.FindById(2)!;
        campaign.RecordResponse(8, CampaignResponse.Booked, 4, Now);

        // Act
        repository.SaveResponse(campaign.Id, campaign.Targets.Single(target => target.CustomerId == 8));
        CampaignTarget saved = repository.FindById(2)!.Targets.Single(target => target.CustomerId == 8);

        // Assert
        Assert.Equal(CampaignResponse.Booked, saved.Response);
        Assert.Equal(Now, saved.RespondedAt);
        Assert.Equal(4, saved.RecordedById);
        Assert.Equal(ContactChannel.Email, saved.Channel);
        Assert.Equal(2, repository.GetAll().Single(row => row.Id == 2).ResponseCount);
    }

    [Theory]
    [InlineData(29, true)] // on campaign 1, never answered: Q13 still counts it
    [InlineData(1, true)]
    [InlineData(12, false)]
    public void IsTargetOfAny_Seed_AnyListAnsweredOrNot(int customerId, bool expected)
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CampaignRepository(unitOfWork);

        // Act
        bool isTarget = repository.IsTargetOfAny(customerId);

        // Assert
        Assert.Equal(expected, isTarget);
    }

    [Fact]
    public void GetSegmentSources_Seed_EveryCustomerWithCompletedStaysOnly()
    {
        // Arrange: customer 1 checked out 5 times; 23 twice (64 is still in progress); 29 never booked;
        // 30 only has a cancelled booking.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        IReadOnlyList<CustomerSegmentSource> sources = repository.GetSegmentSources();

        // Assert
        Assert.Equal(Enumerable.Range(1, 30), sources.Select(source => source.CustomerId));
        CustomerSegmentSource bao = sources[0];
        Assert.Equal("VIP", bao.Tier.Name);
        Assert.Equal(new DateTime(1985, 2, 14), bao.DateOfBirth);
        Assert.Equal(5, bao.StayCheckOutDates.Count);
        Assert.Equal(new DateTime(2026, 11, 11, 10, 48, 0), bao.StayCheckOutDates[^1]);
        Assert.Equal(
            [new DateTime(2026, 10, 24, 10, 58, 0), new DateTime(2026, 11, 17, 10, 10, 0)],
            sources[22].StayCheckOutDates);
        Assert.Empty(sources[28].StayCheckOutDates);
        Assert.Empty(sources[29].StayCheckOutDates);
        Assert.False(sources[29].MarketingConsent);
    }

    [Fact]
    public void GetSegmentSources_LapsedSegmentOnFifteenthOfNovember_GivesTheListOfCampaignTwo()
    {
        // Arrange: 6, 7, 8 last checked out at least 180 days before 15/11 (9 is 179 days, just outside);
        // 7 refused offers, so the list of campaign 2 in the seed is 6 and 8.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);
        var segment = new LapsedGuestSegment(180);
        DateTime startDate = new(2026, 11, 15);

        // Act: the same mapping CampaignService will do.
        List<CustomerSegmentSource> inSegment = repository.GetSegmentSources()
            .Where(source => segment.Includes(
                new SegmentCandidate(source.CustomerId, source.Tier, source.DateOfBirth, source.StayCheckOutDates),
                startDate))
            .ToList();

        // Assert
        Assert.Equal([6, 7, 8], inSegment.Select(source => source.CustomerId));
        Assert.Equal([6, 8], inSegment.Where(source => source.MarketingConsent).Select(source => source.CustomerId));
    }

    private static Campaign NewCampaign()
    {
        return new Campaign(
            0, "Quà sinh nhật tháng 12", "BIRTHDAY", "Tặng bánh sinh nhật và giảm 15% giá phòng.",
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), 2, Now);
    }
}
