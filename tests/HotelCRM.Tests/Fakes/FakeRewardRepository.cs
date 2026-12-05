using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Fakes;

/// <summary>Rewards kept in memory.</summary>
internal sealed class FakeRewardRepository : IRewardRepository
{
    private readonly Dictionary<int, Reward> _rewards = new();

    public List<Reward> Added { get; } = new();

    public List<int> Updated { get; } = new();

    public void Put(Reward reward)
    {
        _rewards[reward.Id] = reward;
    }

    public IReadOnlyList<Reward> GetAll()
    {
        return _rewards.Values.ToList();
    }

    public Reward? FindById(int id)
    {
        return _rewards.GetValueOrDefault(id);
    }

    public int Add(Reward reward)
    {
        Added.Add(reward);
        return 100 + Added.Count;
    }

    public void Update(Reward reward)
    {
        Updated.Add(reward.Id);
        _rewards[reward.Id] = reward;
    }
}
