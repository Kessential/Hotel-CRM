using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F7.2 / UC09: the point ledger and reward redemption, Master-Detail (09-giao-dien.md 4.7). Without <c>?id=</c>
/// the page finds a customer; with it, it shows the customer's points and three tabs: ledger, redeem, redemptions.
/// The customer care agent may not open it.
/// </summary>
/// <remarks>
/// The page has two forms (redeem, cancel). Each handler binds only its own form as a handler parameter with its
/// own prefix.
/// </remarks>
public sealed class frm205_nv_loyaltyModel : PageModel
{
    /// <summary>Tab "Sổ điểm", the one shown when the address names none.</summary>
    public const string LedgerTab = "ledger";

    /// <summary>Tab "Đổi quà".</summary>
    public const string RedeemTab = "redeem";

    /// <summary>Tab "Lượt đổi".</summary>
    public const string HistoryTab = "history";

    private readonly LoyaltyService _loyalty;

    /// <summary>Creates the page with the request's LoyaltyService.</summary>
    public frm205_nv_loyaltyModel(LoyaltyService loyalty)
    {
        _loyalty = loyalty;
    }

    /// <summary>One page of customers: the Master table; null on the detail page.</summary>
    public PagedResult<CustomerRow>? Customers { get; private set; }

    /// <summary>Text of the filter box.</summary>
    public string? Keyword { get; private set; }

    /// <summary>The customer shown on the detail page (<c>?id=</c>), or null on the list.</summary>
    public LoyaltyAccount? Account { get; private set; }

    /// <summary>One page of the ledger, newest first. The balance of each line counts every earlier line.</summary>
    public PagedResult<PointLedgerRow>? Ledger { get; private set; }

    /// <summary>Every reward, for the "Đổi quà" tab.</summary>
    public IReadOnlyList<Reward> Rewards { get; private set; } = [];

    /// <summary>Tab to show: <see cref="LedgerTab"/>, <see cref="RedeemTab"/> or <see cref="HistoryTab"/>.</summary>
    public string Tab { get; private set; } = LedgerTab;

    /// <summary>Fields of the redeem modals.</summary>
    public RedeemInput RedeemForm { get; set; } = new();

    /// <summary>Fields of the cancel modal.</summary>
    public CancelInput CancelForm { get; set; } = new();

    /// <summary>
    /// The list (<paramref name="id"/> null) or the points of one customer. A refusal goes back to the parent page
    /// with the toast: home for the list, the list for a customer.
    /// </summary>
    public IActionResult OnGet(int? id, string? keyword, string? tab)
    {
        Keyword = keyword;
        Tab = tab ?? LedgerTab;
        // The pager belongs to the ledger, so a page link always lands on that tab.
        if (Request.Query.ContainsKey(TableQuery.PageKey))
        {
            Tab = LedgerTab;
        }

        return ErrorHandler.Run(this, () => ShowPage(id), () => id is null
            ? RedirectToPage("/frm001_main")
            : RedirectToPage("/frm205_nv_loyalty", new { id = (int?)null }));
    }

    /// <summary>"Thực hiện" of a redeem modal → <see cref="LoyaltyService.Redeem"/> for the customer <paramref name="id"/>.</summary>
    public IActionResult OnPostRedeem(int? id, [Bind(Prefix = nameof(RedeemForm))] RedeemInput redeemForm)
    {
        // A fresh GET keeps the toast but requires a new confirmation after a refusal.
        IActionResult BackToRewards() => RedirectToPage("/frm205_nv_loyalty", new { id, tab = RedeemTab });

        return ErrorHandler.Run(this, () =>
        {
            if (id is null || redeemForm.RewardId is null)
            {
                TempData[ToastKeys.Error] = "Yêu cầu đổi quà thiếu mã khách hoặc mã quà.";
                return RedirectToPage("/frm205_nv_loyalty", new { id });
            }

            RedeemResult result = _loyalty.Redeem(HttpContext.GetActor(), id.Value, redeemForm.RewardId.Value, redeemForm.ExpectedCount);
            TempData[ToastKeys.Success] =
                $"Đã đổi quà {result.RewardName}, trừ {Fmt.Number(result.PointsSpent)} điểm. " +
                $"Số dư còn {Fmt.Number(result.BalanceAfter)} điểm.";
            return BackToRewards();
        }, BackToRewards);
    }

    /// <summary>"Thực hiện" of the cancel modal → <see cref="LoyaltyService.CancelRedemption"/>.</summary>
    public IActionResult OnPostCancelRedemption(int? id, [Bind(Prefix = nameof(CancelForm))] CancelInput cancelForm)
    {
        CancelForm = cancelForm;
        Tab = HistoryTab;
        return ErrorHandler.Run(this, () =>
        {
            if (cancelForm.RedemptionId is null)
            {
                TempData[ToastKeys.Error] = "Yêu cầu hủy thiếu mã lượt đổi.";
                return RedirectToPage("/frm205_nv_loyalty", new { id, tab = HistoryTab });
            }

            _loyalty.CancelRedemption(HttpContext.GetActor(), cancelForm.RedemptionId.Value);
            TempData[ToastKeys.Success] = $"Đã hủy lượt đổi {cancelForm.RedemptionId}, hoàn điểm cho khách.";
            return RedirectToPage("/frm205_nv_loyalty", new { id, tab = HistoryTab });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>Why the points changed. A positive redemption line is the refund of a cancelled redemption.</summary>
    public static string ReasonText(PointLedgerRow line)
    {
        return line.Reason switch
        {
            PointReason.Stay => "Tích điểm lưu trú",
            PointReason.Goodwill => "Điểm thiện chí",
            _ => line.Points < 0 ? "Đổi quà" : "Hoàn điểm đổi quà",
        };
    }

    /// <summary>Points of a ledger line with their sign: "+500", "-300".</summary>
    public static string SignedPoints(int points)
    {
        return points > 0 ? "+" + Fmt.Number(points) : Fmt.Number(points);
    }

    /// <summary>Badge of the "Đổi được?" column, from the answer of the reward (Q10).</summary>
    public static StatusBadge RedeemBadge(RedemptionBlock? block)
    {
        return block switch
        {
            null => new StatusBadge("Có", Tone.Success),
            RedemptionBlock.Inactive => new StatusBadge("Ngừng áp dụng", Tone.Neutral),
            RedemptionBlock.OutOfStock => new StatusBadge("Hết quà", Tone.Danger),
            RedemptionBlock.TierTooLow => new StatusBadge("Chưa đủ hạng", Tone.Warning),
            _ => new StatusBadge("Thiếu điểm", Tone.Warning),
        };
    }

    /// <summary>Badge of a redemption's status.</summary>
    public static StatusBadge RedemptionBadge(RedemptionStatus status)
    {
        return status == RedemptionStatus.Completed
            ? new StatusBadge("Đã đổi", Tone.Success)
            : new StatusBadge("Đã hủy", Tone.Neutral);
    }

    /// <summary>
    /// Values the "Đổi quà" button of a reward puts in its modal. form.js empties the modal it opens, also the
    /// hidden reward id, so the button has to give it back.
    /// </summary>
    public static string RedeemValues(Reward reward, int expectedCount)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["RedeemForm.ExpectedCount"] = expectedCount.ToString(CultureInfo.InvariantCulture),
            ["RedeemForm.RewardId"] = reward.Id.ToString(CultureInfo.InvariantCulture),
        });
    }

    /// <summary>Values the "Hủy lượt đổi" button of a row puts in the cancel modal (form.js).</summary>
    public static string CancelValues(RedemptionRow row)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["CancelForm.RedemptionId"] = row.Id.ToString(CultureInfo.InvariantCulture),
        });
    }

    private IActionResult ShowPage(int? id)
    {
        Employee actor = HttpContext.GetActor();
        // The reads below are open to every role (frm201 shows the ledger too); this page is not (09-giao-dien.md 4.2).
        actor.EnsureCanRedeemRewards();

        if (id is not int customerId)
        {
            Customers = _loyalty.SearchCustomers(Keyword, TableQuery.Read(Request));
            return TableQuery.PastLastPage(Request, Customers) ?? Page();
        }

        Account = _loyalty.GetLedger(customerId);
        PageRequest page = TableQuery.Read(Request);
        Ledger = new PagedResult<PointLedgerRow>(
            Account.Ledger.Skip(page.Skip).Take(page.Size).ToList(), Account.Ledger.Count, page);
        Rewards = _loyalty.GetRewards();
        return TableQuery.PastLastPage(Request, Ledger) ?? Page();
    }

    // After a refused POST the page is shown again with the toast, so its data is loaded again. That load is refused
    // too when the employee may not open the page (a request sent by hand): then go home.
    private IActionResult ShowPageAfterRefusal(int? id)
    {
        return ErrorHandler.Run(this, () => ShowPage(id), () => RedirectToPage("/frm001_main"));
    }

    /// <summary>Redeem form: the reward of the modal. The customer is the page's <c>?id=</c>.</summary>
    public sealed class RedeemInput
    {
        /// <summary>Reward to hand over.</summary>
        [Required]
        public int? RewardId { get; set; }

        /// <summary>All customer redemptions, including cancelled ones, when the page loaded.</summary>
        public int? ExpectedCount { get; set; }
    }

    /// <summary>Cancel form, filled by the row button.</summary>
    public sealed class CancelInput
    {
        /// <summary>Redemption to cancel.</summary>
        [Required]
        public int? RedemptionId { get; set; }
    }
}
