namespace HotelCRM.Domain.Loyalty;

/// <summary>Storage of the reward catalogue (table <c>rewards</c>). The catalogue is short, so it is read whole.</summary>
public interface IRewardRepository
{
    /// <summary>Every reward, ordered by points cost.</summary>
    IReadOnlyList<Reward> GetAll();

    /// <summary>The reward with this Id.</summary>
    /// <exception cref="Common.BusinessRuleException">There is no such reward.</exception>
    Reward GetRequired(int rewardId);

    /// <summary>Id for a new reward.</summary>
    int NextId();

    /// <summary>Inserts a new reward or writes back a changed one (catalogue data, stock).</summary>
    void Save(Reward reward);
}
