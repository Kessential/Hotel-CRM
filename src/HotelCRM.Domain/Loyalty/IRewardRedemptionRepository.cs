namespace HotelCRM.Domain.Loyalty;

/// <summary>
/// Reads and writes redemptions in <c>reward_redemptions</c>. Implemented by the DAL
/// (<c>RewardRedemptionRepository</c>). A redemption is never deleted, only cancelled.
/// </summary>
public interface IRewardRedemptionRepository
{
    /// <summary>Returns the redemption with the given Id, with its stored status, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    RewardRedemption? FindById(int id);

    /// <summary>
    /// Saves a new redemption and returns the Id SQLite gave it; <see cref="RewardRedemption.Id"/> is ignored. The
    /// caller reads it back by that Id to build its ledger line (<see cref="PointTransaction.ForRedemption"/>).
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written.</exception>
    int Add(RewardRedemption redemption);

    /// <summary>Writes the status of an existing redemption (cancelled by <see cref="Reward.CancelRedemption"/>).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written.</exception>
    void Update(RewardRedemption redemption);

    /// <summary>Every redemption of one customer with the reward's name, newest first ("Lượt đổi" tab of frm205).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<RedemptionRow> GetByCustomer(int customerId);
}
