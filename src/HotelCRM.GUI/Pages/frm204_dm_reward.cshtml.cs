using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F7.1 / UC09 (extension): the reward catalogue, one table without a detail page (09-giao-dien.md 4.6). The
/// administrator adds and edits; the other roles read, with the buttons locked and a line saying why. A reward is
/// never deleted: it is taken out of use by clearing "Còn áp dụng", so old redemptions keep their gift.
/// </summary>
public sealed class frm204_dm_rewardModel : PageModel
{
    /// <summary>Line under the page header when the buttons are locked.</summary>
    public const string LockedReason = "Chỉ Admin thêm, sửa danh mục quà.";

    private readonly LoyaltyService _loyalty;

    /// <summary>Creates the page with the request's LoyaltyService.</summary>
    public frm204_dm_rewardModel(LoyaltyService loyalty)
    {
        _loyalty = loyalty;
    }

    /// <summary>Every reward, inactive ones too, cheapest first.</summary>
    public IReadOnlyList<Reward> Rewards { get; private set; } = [];

    /// <summary>
    /// Whether the add and edit buttons are enabled: asked from the employee's own permission (Q6). Only the second
    /// barrier; LoyaltyService checks again.
    /// </summary>
    public bool CanManage { get; private set; }

    /// <summary>Fields of the add/edit modal.</summary>
    [BindProperty]
    public RewardInput Input { get; set; } = new();

    /// <summary>The tiers of the "Hạng tối thiểu" list, lowest first, walked along the ladder of the Domain.</summary>
    public static IReadOnlyList<MembershipTier> Tiers { get; } = ReadTiers();

    /// <summary>The catalogue. A database error goes back to the home page with the toast.</summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>"Thêm quà" or "Sửa" on a row → <see cref="LoyaltyService.SaveReward"/>.</summary>
    public IActionResult OnPostSave()
    {
        return ErrorHandler.Run(this, () =>
        {
            // The list only offers real tiers; a hand-made request may send anything else.
            MembershipTier? minTier = Tiers.FirstOrDefault(tier => tier.Name == Input.MinTier);
            if (!string.IsNullOrEmpty(Input.MinTier) && minTier is null)
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.MinTier)}", "Hạng không hợp lệ.");
            }

            if (!ModelState.IsValid)
            {
                return ShowPage();
            }

            _loyalty.SaveReward(
                HttpContext.GetActor(),
                Input.Id,
                Input.Name!,
                Input.PointsCost!.Value,
                minTier!,
                Input.Quantity!.Value,
                Input.IsActive,
                Input.OriginalQuantity);
            TempData[ToastKeys.Success] = Input.Id is null
                ? $"Đã thêm quà {Input.Name!.Trim()}."
                : $"Đã lưu quà {Input.Name!.Trim()}.";
            return RedirectToPage("/frm204_dm_reward");
        }, ShowPageAfterRefusal);
    }

    /// <summary>
    /// Badge of the "Trạng thái" column; the colour only repeats the text. A gift still offered but with none left
    /// cannot be redeemed, so it says "Hết quà" rather than a green "Còn áp dụng".
    /// </summary>
    public static StatusBadge ActiveBadge(Reward reward)
    {
        if (!reward.IsActive)
        {
            return new StatusBadge("Ngừng áp dụng", Tone.Neutral);
        }

        return reward.Quantity == 0
            ? new StatusBadge("Hết quà", Tone.Warning)
            : new StatusBadge("Còn áp dụng", Tone.Success);
    }

    /// <summary>Values "Thêm quà" puts in the empty modal: the lowest tier, and the gift offered.</summary>
    public static string NewValues()
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["Input.MinTier"] = Tiers[0].Name,
            ["Input.IsActive"] = "true",
        });
    }

    /// <summary>Values the "Sửa" button of a row puts in the modal (form.js).</summary>
    public static string EditValues(Reward reward)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["Input.Id"] = reward.Id.ToString(CultureInfo.InvariantCulture),
            ["Input.Name"] = reward.Name,
            ["Input.PointsCost"] = reward.PointsCost.ToString(CultureInfo.InvariantCulture),
            ["Input.MinTier"] = reward.MinTier.Name,
            ["Input.OriginalQuantity"] = reward.Quantity.ToString(CultureInfo.InvariantCulture),
            ["Input.Quantity"] = reward.Quantity.ToString(CultureInfo.InvariantCulture),
            ["Input.IsActive"] = reward.IsActive ? "true" : "false",
        });
    }

    private static IReadOnlyList<MembershipTier> ReadTiers()
    {
        var tiers = new List<MembershipTier>();
        for (MembershipTier? tier = new StandardTier(); tier is not null; tier = tier.Next())
        {
            tiers.Add(tier);
        }

        return tiers;
    }

    private IActionResult ShowPage()
    {
        Employee actor = HttpContext.GetActor();
        Rewards = _loyalty.GetRewards();
        CanManage = actor.CanManageCatalogs();
        return Page();
    }

    // After a refused POST the modal opens again over the page, so the catalogue is loaded again. If that load fails
    // too (the database is gone), go home.
    private IActionResult ShowPageAfterRefusal()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>Reward form fields (InputModel of the GUI, not the Reward entity).</summary>
    public sealed class RewardInput
    {
        /// <summary>Null when adding; the reward being edited otherwise.</summary>
        public int? Id { get; set; }

        /// <summary>Stock shown when editing, independent of the requested new quantity.</summary>
        public int? OriginalQuantity { get; set; }

        /// <summary>Name of the gift.</summary>
        [Required(ErrorMessage = "Nhập tên quà.")]
        public string? Name { get; set; }

        /// <summary>Points a customer spends for one unit.</summary>
        [Required(ErrorMessage = "Nhập điểm quy đổi.")]
        [Range(1, int.MaxValue, ErrorMessage = "Điểm quy đổi phải lớn hơn 0.")]
        public int? PointsCost { get; set; }

        /// <summary>Name of the lowest tier allowed to redeem the gift.</summary>
        [Required(ErrorMessage = "Chọn hạng tối thiểu.")]
        public string? MinTier { get; set; }

        /// <summary>Units in stock.</summary>
        [Required(ErrorMessage = "Nhập số lượng.")]
        [Range(0, int.MaxValue, ErrorMessage = "Số lượng không được âm.")]
        public int? Quantity { get; set; }

        /// <summary>Whether the gift is still offered.</summary>
        public bool IsActive { get; set; }
    }
}
