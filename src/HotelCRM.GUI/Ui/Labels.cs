using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Vietnamese labels and chip colours for values stored in English (enums, tier names).
/// The tier takes its label from the tier class itself (<see cref="MembershipTier.DisplayName"/>),
/// so a new tier needs no change here.
/// </summary>
public static class Labels
{
    /// <summary>Every tier from the lowest up, for filter lists.</summary>
    public static IEnumerable<MembershipTier> Tiers()
    {
        for (MembershipTier? tier = new StandardTier(); tier is not null; tier = tier.Next())
        {
            yield return tier;
        }
    }

    /// <summary>Label and CSS class of a tier chip; the class is "hc-tier-" + the stored name in lower case.</summary>
    public static Chip Tier(string tierName)
    {
        return new Chip(MembershipTier.FromName(tierName).DisplayName, "hc-tier-" + tierName.ToLowerInvariant());
    }

    /// <summary>Booking status chip: Đã đặt (info), Đang ở (brand), Đã trả phòng (ok), Đã hủy (muted).</summary>
    public static Chip Booking(BookingStatus status)
    {
        return status switch
        {
            BookingStatus.Reserved => new Chip("Đã đặt", "hc-chip-info"),
            BookingStatus.CheckedIn => new Chip("Đang ở", "hc-chip-brand"),
            BookingStatus.CheckedOut => new Chip("Đã trả phòng", "hc-chip-ok"),
            _ => new Chip("Đã hủy", "hc-chip-mut"),
        };
    }

    /// <summary>Q10 state of a gift for one customer, as on the gift card of frm205.</summary>
    public static Chip Redeem(RedeemCheck check)
    {
        return check switch
        {
            RedeemCheck.Allowed => new Chip("Đổi được", "hc-chip-ok"),
            RedeemCheck.NotEnoughPoints => new Chip("Thiếu điểm", "hc-chip-bad"),
            RedeemCheck.TierTooLow => new Chip("Chưa đủ hạng", "hc-chip-warn"),
            RedeemCheck.OutOfStock => new Chip("Hết quà", "hc-chip-mut"),
            _ => new Chip("Ngừng áp dụng", "hc-chip-mut"),
        };
    }

    /// <summary>Redemption status.</summary>
    public static Chip Redemption(RedemptionStatus status)
    {
        return status == RedemptionStatus.Completed ? new Chip("Đã đổi", "hc-chip-ok") : new Chip("Đã hủy", "hc-chip-mut");
    }

    /// <summary>How an interaction took place.</summary>
    public static string Channel(ContactChannel channel)
    {
        return channel switch
        {
            ContactChannel.FrontDesk => "Tại quầy",
            ContactChannel.Phone => "Điện thoại",
            ContactChannel.Email => "Email",
            _ => "Hệ thống",
        };
    }

    /// <summary>Why points changed.</summary>
    public static string PointReason(PointReason reason)
    {
        return reason switch
        {
            Domain.Loyalty.PointReason.Stay => "Lưu trú",
            Domain.Loyalty.PointReason.Goodwill => "Điểm thiện chí",
            _ => "Đổi quà",
        };
    }
}
