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
    private const int MaxImagePathLength = 200;

    /// <summary>Creates a reward and checks its data.</summary>
    /// <exception cref="ValidationException">Name is empty, cost is not positive, minimum tier is missing or quantity is negative.</exception>
    public Reward(int id, string name, int pointsCost, MembershipTier minTier, int quantity, bool isActive)
    {
        Id = id;
        (Name, PointsCost, MinTier, Quantity, IsActive) = Validate(name, pointsCost, minTier, quantity, isActive);
    }

    /// <inheritdoc />
    public int Id { get; }

    /// <summary>Name of the gift.</summary>
    public string Name { get; private set; }

    /// <summary>Points a customer spends for one unit.</summary>
    public int PointsCost { get; private set; }

    /// <summary>Q10: lowest membership tier allowed to redeem this gift.</summary>
    public MembershipTier MinTier { get; private set; }

    /// <summary>Units left in stock.</summary>
    public int Quantity { get; private set; }

    /// <summary>Whether the gift is still offered.</summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Picture of the gift shown on the gift cards, as a site-relative path such as "/uploads/rewards/x.jpg";
    /// null shows the default gift icon. Changed with <see cref="ChangeImage"/>, e.g. a new picture for Tết.
    /// </summary>
    public string? ImagePath { get; private set; }

    /// <summary>
    /// Changes the catalogue data of the gift (frm204). Every field is checked before any is assigned, so a failed
    /// update leaves the gift unchanged. Redemptions already made keep the points fixed when they were made.
    /// </summary>
    /// <exception cref="ValidationException">Same conditions as the constructor.</exception>
    public void Update(string name, int pointsCost, MembershipTier minTier, int quantity, bool isActive)
    {
        (Name, PointsCost, MinTier, Quantity, IsActive) = Validate(name, pointsCost, minTier, quantity, isActive);
    }

    /// <summary>Sets or removes the picture of the gift. The screen saves the file first and passes its path.</summary>
    /// <param name="imagePath">Site-relative path starting with "/", or null to go back to the default icon.</param>
    /// <exception cref="ValidationException">The path is not site-relative, contains "..", or is longer than 200 characters.</exception>
    public void ChangeImage(string? imagePath)
    {
        if (imagePath is not null
            && (!imagePath.StartsWith('/') || imagePath.Contains("..", StringComparison.Ordinal) || imagePath.Length > MaxImagePathLength))
        {
            throw new ValidationException("Đường dẫn ảnh quà không hợp lệ.");
        }

        ImagePath = imagePath;
    }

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

    /// <summary>Checks the catalogue data and returns it cleaned; shared by the constructor and <see cref="Update"/>.</summary>
    private static (string Name, int PointsCost, MembershipTier MinTier, int Quantity, bool IsActive) Validate(
        string name, int pointsCost, MembershipTier minTier, int quantity, bool isActive)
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

        if (minTier is null)
        {
            throw new ValidationException("Phải chọn hạng tối thiểu của quà.");
        }

        return (name.Trim(), pointsCost, minTier, quantity, isActive);
    }
}
