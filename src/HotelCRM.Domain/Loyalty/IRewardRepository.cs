namespace HotelCRM.Domain.Loyalty;

/// <summary>
/// Reads and writes the reward catalogue in <c>rewards</c> (frm204, and the "Đổi quà" tab of frm205). Implemented by
/// the DAL (<c>RewardRepository</c>).
/// </summary>
public interface IRewardRepository
{
    /// <summary>
    /// Every reward, inactive ones too, ordered by points cost then name. The catalogue is a short list that both
    /// pages show whole, so it is read in one query without paging.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Reward> GetAll();

    /// <summary>Returns the reward with the given Id, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Reward? FindById(int id);

    /// <summary>Saves a new reward and returns the Id SQLite gave it; <see cref="Reward.Id"/> is ignored.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written, for example the name is already used.</exception>
    int Add(Reward reward);

    /// <summary>
    /// Writes every field of an existing reward, the stock included: an edit on frm204, or the unit taken by
    /// <see cref="Reward.Redeem"/> or put back by <see cref="Reward.CancelRedemption"/> (Q10).
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">
    /// The row could not be written, for example the name is already used or the stock would go below 0.
    /// </exception>
    void Update(Reward reward);
}
