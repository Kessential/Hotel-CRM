namespace HotelCRM.Domain.Loyalty;

/// <summary>Storage of the reward catalogue (table <c>rewards</c>). The catalogue is short, so it is read whole.</summary>
public interface IRewardRepository
{
    /// <summary>Every reward, ordered by points cost.</summary>
    IReadOnlyList<Reward> GetAll();

    /// <summary>The reward with this Id.</summary>
    /// <exception cref="Common.BusinessRuleException">There is no such reward.</exception>
    Reward GetRequired(int rewardId);

    /// <summary>Writes back a changed reward (stock).</summary>
    void Save(Reward reward);
}
