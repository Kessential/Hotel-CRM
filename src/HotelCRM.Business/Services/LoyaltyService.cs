using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Business.Services;

/// <summary>
/// Use case UC09 "Sổ điểm và đổi quà" (F7, frm204, frm205, BM6). The service reads the customer, the gift and the
/// balance; <see cref="Reward"/> decides Q10 and keeps its stock. Still to come with SQLite: one transaction per
/// redemption, and the actor check once login exists.
/// </summary>
public sealed class LoyaltyService
{
    private readonly IRewardRepository _rewards;
    private readonly IRedemptionRepository _redemptions;
    private readonly ICustomerRepository _customers;
    private readonly IPointLedgerRepository _ledger;

    /// <summary>Creates the service; every dependency is an interface given by Program.cs.</summary>
    public LoyaltyService(
        IRewardRepository rewards,
        IRedemptionRepository redemptions,
        ICustomerRepository customers,
        IPointLedgerRepository ledger)
    {
        _rewards = rewards;
        _redemptions = redemptions;
        _customers = customers;
        _ledger = ledger;
    }

    /// <summary>The reward catalogue (frm204, and the gift cards of frm205).</summary>
    public IReadOnlyList<Reward> GetRewards()
    {
        return _rewards.GetAll();
    }

    /// <summary>
    /// Adds a gift to the catalogue (frm204). Steps: 1. turn the stored tier name into its tier class;
    /// 2. create the gift, which checks its data; 3. save it.
    /// </summary>
    /// <returns>The new gift, for the confirmation message.</returns>
    public Reward AddReward(string name, int pointsCost, string minTierName, int quantity, bool isActive)
    {
        Reward reward = new(_rewards.NextId(), name, pointsCost, MembershipTier.FromName(minTierName), quantity, isActive);
        _rewards.Save(reward);
        return reward;
    }

    /// <summary>
    /// Changes a gift (frm204). Steps: 1. read the gift; 2. the gift checks and takes the new data;
    /// 3. save it. Past redemptions keep the points fixed when they were made.
    /// </summary>
    public void UpdateReward(int rewardId, string name, int pointsCost, string minTierName, int quantity, bool isActive)
    {
        Reward reward = _rewards.GetRequired(rewardId);
        reward.Update(name, pointsCost, MembershipTier.FromName(minTierName), quantity, isActive);
        _rewards.Save(reward);
    }

    /// <summary>
    /// Sets or removes the picture of a gift (frm204), for example a new picture for each season.
    /// Steps: 1. read the gift; 2. the gift checks the path; 3. save it.
    /// </summary>
    /// <returns>The previous picture path, so the screen can delete a file it uploaded earlier.</returns>
    public string? ChangeRewardImage(int rewardId, string? imagePath)
    {
        Reward reward = _rewards.GetRequired(rewardId);
        string? previous = reward.ImagePath;
        reward.ChangeImage(imagePath);
        _rewards.Save(reward);
        return previous;
    }

    /// <summary>Redemptions of one customer, newest first (tab "Lượt đổi").</summary>
    public IReadOnlyList<RewardRedemption> GetRedemptions(int customerId)
    {
        return _redemptions.GetByCustomer(customerId);
    }

    /// <summary>Points the customer can spend now.</summary>
    public int GetBalance(int customerId)
    {
        return _ledger.GetBalance(customerId);
    }

    /// <summary>
    /// Redeems a gift (Q10). Steps: 1. read the customer and the gift; 2. read the balance;
    /// 3. the gift checks it is offered, in stock, allowed for the tier and affordable, takes one unit and
    /// creates the redemption with the cost fixed; 4. write a negative ledger line; 5. save the gift and the
    /// redemption. The tier does not change: spent points are not taken from lifetime points.
    /// </summary>
    /// <returns>The new redemption, for the confirmation message.</returns>
    public RewardRedemption Redeem(int customerId, int rewardId, int employeeId, DateTime now)
    {
        Customer customer = _customers.GetRequired(customerId);
        Reward reward = _rewards.GetRequired(rewardId);
        int balance = _ledger.GetBalance(customer.Id);
        RewardRedemption redemption = reward.Redeem(_redemptions.NextId(), customer.Id, customer.Tier, balance, employeeId, now);
        _ledger.Add(PointTransaction.ForRedemption(_ledger.NextId(), redemption));
        _rewards.Save(reward);
        _redemptions.Save(redemption);
        return redemption;
    }

    /// <summary>
    /// Cancels a redemption. Steps: 1. read the redemption and its gift; 2. the gift cancels it (fails when it
    /// is already cancelled) and puts the unit back; 3. write a positive ledger line with the same points;
    /// 4. save the gift and the redemption.
    /// </summary>
    public void CancelRedemption(int redemptionId, DateTime now)
    {
        RewardRedemption redemption = _redemptions.GetRequired(redemptionId);
        Reward reward = _rewards.GetRequired(redemption.RewardId);
        reward.CancelRedemption(redemption);
        _ledger.Add(PointTransaction.ForRefund(_ledger.NextId(), redemption, now));
        _rewards.Save(reward);
        _redemptions.Save(redemption);
    }
}
