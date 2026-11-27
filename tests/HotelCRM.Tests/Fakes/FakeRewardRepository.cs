using HotelCRM.Domain.Common;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Fakes;

/// <summary>Reward catalogue kept in a list.</summary>
internal sealed class FakeRewardRepository : IRewardRepository
{
    public List<Reward> Items { get; } = new();

    public IReadOnlyList<Reward> GetAll()
    {
        return Items;
    }

    public Reward GetRequired(int rewardId)
    {
        return Items.FirstOrDefault(r => r.Id == rewardId)
            ?? throw new BusinessRuleException($"Reward {rewardId} does not exist.");
    }

    public int NextId()
    {
        return Items.Count + 1;
    }

    public void Save(Reward reward)
    {
        if (!Items.Contains(reward))
        {
            Items.Add(reward);
        }
    }
}
