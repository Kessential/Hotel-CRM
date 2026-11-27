namespace HotelCRM.Domain.Loyalty;

/// <summary>Storage of reward redemptions (table <c>reward_redemptions</c>).</summary>
public interface IRedemptionRepository
{
    /// <summary>The redemption with this Id.</summary>
    /// <exception cref="Common.BusinessRuleException">There is no such redemption.</exception>
    RewardRedemption GetRequired(int redemptionId);

    /// <summary>Redemptions of one customer, newest first.</summary>
    IReadOnlyList<RewardRedemption> GetByCustomer(int customerId);

    /// <summary>Id for a new redemption.</summary>
    int NextId();

    /// <summary>Inserts a new redemption or writes back a cancelled one.</summary>
    void Save(RewardRedemption redemption);
}
