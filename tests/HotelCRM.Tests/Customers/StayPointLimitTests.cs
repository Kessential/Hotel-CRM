using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Customers;

public class StayPointLimitTests
{
    [Fact]
    public void PointsFor_AtLimitAfterRounding_AcceptsOnlyRepresentablePoints()
    {
        MembershipTier tier = new StandardTier();
        Assert.Equal(int.MaxValue, tier.PointsFor(21_474_836_479_999m));
        Assert.Throws<BusinessRuleException>(() => tier.PointsFor(21_474_836_480_000m));
    }

    [Fact]
    public void EarnPoints_OnePastLimit_PreservesLifetimeAndTier()
    {
        Customer customer = CustomerTestData.NewCustomer();
        customer.EarnPoints(int.MaxValue);
        MembershipTier tier = customer.Tier;

        Assert.Throws<BusinessRuleException>(() => customer.EarnPoints(1));
        Assert.Equal(int.MaxValue, customer.LifetimePoints);
        Assert.Same(tier, customer.Tier);
    }
}
