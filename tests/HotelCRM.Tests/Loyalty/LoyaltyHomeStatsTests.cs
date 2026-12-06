using HotelCRM.BLL.Services;
using HotelCRM.Domain.Customers;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Loyalty;

/// <summary>Short checks of <see cref="LoyaltyService.GetHomeStats"/> on fakes only (frm001).</summary>
public class LoyaltyHomeStatsTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 9, 0, 0);

    private readonly FakeCustomerRepository _customers = new();

    [Fact]
    public void GetHomeStats_BirthdaysAround30Days_ListsThoseInTheWindowSoonestFirst()
    {
        // Arrange: 04/01 is day 30 from 05/12, 05/01 is day 31; customer 4 has no date of birth.
        Add(1, new StandardTier(), new DateTime(1985, 1, 4));
        Add(2, new GoldTier(), new DateTime(1990, 12, 5));
        Add(3, new StandardTier(), new DateTime(1992, 1, 5));
        Add(4, new StandardTier(), null);

        // Act
        CustomerHomeStats stats = NewService().GetHomeStats();

        // Assert
        Assert.Equal([2, 1], stats.Birthdays.Select(b => b.CustomerId));
        Assert.Equal([0, 30], stats.Birthdays.Select(b => b.DaysLeft));
        Assert.Equal(new DateTime(2027, 1, 4), stats.Birthdays[1].Date);
    }

    [Fact]
    public void GetHomeStats_Customers_CountsEveryTierEvenWithNone()
    {
        Add(1, new StandardTier(), null);
        Add(2, new GoldTier(), null);
        Add(3, new StandardTier(), null);

        CustomerHomeStats stats = NewService().GetHomeStats();

        Assert.Equal(
            [new TierCount("Standard", 2), new TierCount("Silver", 0), new TierCount("Gold", 1), new TierCount("VIP", 0)],
            stats.Tiers);
    }

    private void Add(int id, MembershipTier tier, DateTime? dateOfBirth)
    {
        _customers.SegmentSources.Add(new CustomerSegmentSource(id, $"Khách {id}", tier, dateOfBirth, true, []));
        _customers.Put(new Customer(
            id, $"Khách {id}", $"09000000{id:00}", $"khach{id}@test.example", $"0010900000{id:00}",
            Customer.VietnameseNationality, dateOfBirth, true, "", Now));
    }

    private LoyaltyService NewService()
    {
        return new LoyaltyService(
            new FakeRewardRepository(), new FakeRewardRedemptionRepository(), new FakePointTransactionRepository(),
            _customers, new FakeUnitOfWork(), new FixedClock(Now));
    }
}
