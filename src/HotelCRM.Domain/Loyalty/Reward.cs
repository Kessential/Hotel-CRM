using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Loyalty;

/// <summary>
/// A gift in the reward catalogue. Decides Q10: whether a customer may redeem it, and keeps its stock
/// in step with the redemptions it creates and cancels.
/// </summary>
public sealed class Reward : IEntity
{
    /// <summary>Creates a reward and checks its data.</summary>
    /// <exception cref="ValidationException">Name is empty, cost is not positive, minimum tier is missing or quantity is negative.</exception>
    public Reward(int id, string name, int pointsCost, MembershipTier minTier, int quantity, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Tên quà tặng không được để trống.");
        }

        if (pointsCost <= 0)
        {
            throw new ValidationException("Điểm quy đổi phải lớn hơn 0.");
        }

        if (quantity < 0)
        {
            throw new ValidationException("Số lượng quà không được âm.");
        }

        Id = id;
        Name = name.Trim();
        PointsCost = pointsCost;
        MinTier = minTier ?? throw new ValidationException("Phải chọn hạng tối thiểu của quà.");
        Quantity = quantity;
        IsActive = isActive;
    }

    /// <inheritdoc />
    public int Id { get; }

    /// <summary>Name of the gift.</summary>
    public string Name { get; }

    /// <summary>Points a customer spends for one unit.</summary>
    public int PointsCost { get; }

    /// <summary>Q10: lowest membership tier allowed to redeem this gift.</summary>
    public MembershipTier MinTier { get; }

    /// <summary>Units left in stock.</summary>
    public int Quantity { get; private set; }

    /// <summary>Whether the gift is still offered.</summary>
    public bool IsActive { get; }

    /// <summary>
    /// Q10: whether the customer may redeem this gift now, and if not, the first reason in this order:
    /// no longer offered, out of stock, tier below <see cref="MinTier"/>, balance below <see cref="PointsCost"/>.
    /// Does not throw, so a screen can label every gift; <see cref="EnsureCanRedeem"/> uses the same answer.
    /// </summary>
    public RedeemCheck CheckRedeem(MembershipTier customerTier, int pointBalance)
    {
        if (!IsActive)
        {
            return RedeemCheck.Inactive;
        }

        if (Quantity == 0)
        {
            return RedeemCheck.OutOfStock;
        }

        if (!customerTier.IsAtLeast(MinTier))
        {
            return RedeemCheck.TierTooLow;
        }

        return pointBalance < PointsCost ? RedeemCheck.NotEnoughPoints : RedeemCheck.Allowed;
    }

    /// <summary>
    /// Q10: stops the redemption when <see cref="CheckRedeem"/> does not allow it.
    /// The service looks up the tier and balance; this method decides.
    /// </summary>
    /// <exception cref="BusinessRuleException">The gift cannot be redeemed; the message gives the reason.</exception>
    public void EnsureCanRedeem(MembershipTier customerTier, int pointBalance)
    {
        string? reason = CheckRedeem(customerTier, pointBalance) switch
        {
            RedeemCheck.Inactive => $"Quà \"{Name}\" đã ngừng áp dụng.",
            RedeemCheck.OutOfStock => $"Quà \"{Name}\" đã hết.",
            RedeemCheck.TierTooLow =>
                $"Quà \"{Name}\" dành cho hạng {MinTier.DisplayName} trở lên; khách đang ở hạng {customerTier.DisplayName}.",
            RedeemCheck.NotEnoughPoints => $"Quà \"{Name}\" cần {PointsCost} điểm; khách chỉ còn {pointBalance} điểm.",
            _ => null,
        };
        if (reason is not null)
        {
            throw new BusinessRuleException(reason);
        }
    }

    /// <summary>
    /// Q10: checks <see cref="EnsureCanRedeem"/>, takes one unit from stock and returns the redemption
    /// with <see cref="PointsCost"/> fixed as the points spent.
    /// </summary>
    /// <exception cref="BusinessRuleException">See <see cref="EnsureCanRedeem"/>.</exception>
    public RewardRedemption Redeem(
        int redemptionId,
        int customerId,
        MembershipTier customerTier,
        int pointBalance,
        int processedById,
        DateTime now)
    {
        EnsureCanRedeem(customerTier, pointBalance);
        Quantity--;
        return new RewardRedemption(redemptionId, customerId, Id, PointsCost, now, processedById);
    }

    /// <summary>Cancels a redemption of this gift and puts the unit back in stock.</summary>
    /// <exception cref="BusinessRuleException">The redemption belongs to another gift or is already cancelled.</exception>
    public void CancelRedemption(RewardRedemption redemption)
    {
        if (redemption.RewardId != Id)
        {
            throw new BusinessRuleException($"Lượt đổi quà {redemption.Id} không thuộc quà \"{Name}\".");
        }

        redemption.Cancel();
        Quantity++;
    }
}
