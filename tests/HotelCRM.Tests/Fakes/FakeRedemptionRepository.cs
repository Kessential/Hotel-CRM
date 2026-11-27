using HotelCRM.Domain.Common;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Fakes;

/// <summary>Redemptions kept in a list.</summary>
internal sealed class FakeRedemptionRepository : IRedemptionRepository
{
    public List<RewardRedemption> Items { get; } = new();

    public RewardRedemption GetRequired(int redemptionId)
    {
        return Items.FirstOrDefault(r => r.Id == redemptionId)
            ?? throw new BusinessRuleException($"Redemption {redemptionId} does not exist.");
    }

    public IReadOnlyList<RewardRedemption> GetByCustomer(int customerId)
    {
        return Items.Where(r => r.CustomerId == customerId).ToList();
    }

    public int NextId()
    {
        return Items.Count + 1;
    }

    public void Save(RewardRedemption redemption)
    {
        if (!Items.Contains(redemption))
        {
            Items.Add(redemption);
        }
    }
}
