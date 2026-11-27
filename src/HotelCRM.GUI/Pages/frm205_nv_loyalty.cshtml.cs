using HotelCRM.Business.Services;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;
using HotelCRM.GUI.Demo;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// frm205 "Sổ điểm & đổi quà" (F7.2, UC09, BM6). Master: one customer (picked at the top) with tier and balance.
/// Detail tabs: the gift cards with their Q10 state, the point ledger, the redemptions.
/// </summary>
public sealed class frm205_nv_loyaltyModel : PageModel
{
    /// <summary>Tab keys in the URL (?tab=).</summary>
    public const string RedeemTab = "redeem";
    public const string LedgerTab = "ledger";
    public const string RedemptionsTab = "rd";

    private const int CustomerListSize = 100;

    private readonly CustomerService _customers;
    private readonly LoyaltyService _loyalty;

    /// <summary>The services come from Program.cs (Composition Root).</summary>
    public frm205_nv_loyaltyModel(CustomerService customers, LoyaltyService loyalty)
    {
        _customers = customers;
        _loyalty = loyalty;
    }

    /// <summary>Selected customer; the first customer by name when empty.</summary>
    [BindProperty(SupportsGet = true)]
    public int? Khach { get; set; }

    /// <summary>Open tab.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Tab { get; set; }

    /// <summary>Customers of the picker.</summary>
    public IReadOnlyList<CustomerListRow> CustomerChoices { get; private set; } = [];

    /// <summary>Selected customer with tier and points; null when there is no customer at all.</summary>
    public CustomerProfile? Profile { get; private set; }

    /// <summary>Gifts with the Q10 state for this customer (tab "Đổi quà").</summary>
    public IReadOnlyList<(Reward Reward, RedeemCheck Check)> Gifts { get; private set; } = [];

    /// <summary>Ledger lines (tab "Sổ điểm").</summary>
    public IReadOnlyList<PointLedgerRow> Ledger { get; private set; } = [];

    /// <summary>Redemptions (tab "Lượt đổi").</summary>
    public IReadOnlyList<RewardRedemption> Redemptions { get; private set; } = [];

    /// <summary>Gift names by Id, for the redemption list.</summary>
    public IReadOnlyDictionary<int, string> RewardNames { get; private set; } = new Dictionary<int, string>();

    /// <summary>Reads the customer and the open tab.</summary>
    public void OnGet()
    {
        CustomerChoices = _customers.Search(new CustomerSearch(null, null, false), new PageRequest(1, CustomerListSize, "name")).Items;
        int? id = Khach ?? CustomerChoices.FirstOrDefault()?.Id;
        Profile = id is int customerId ? _customers.FindProfile(customerId) : null;
        if (Profile is null)
        {
            return;
        }

        Khach = Profile.Id;
        IReadOnlyList<Reward> rewards = _loyalty.GetRewards();
        RewardNames = rewards.ToDictionary(r => r.Id, r => r.Name);
        if (Tab == LedgerTab)
        {
            Ledger = _customers.GetPointLedger(Profile.Id);
        }
        else if (Tab == RedemptionsTab)
        {
            Redemptions = _loyalty.GetRedemptions(Profile.Id);
        }
        else
        {
            Tab = RedeemTab;
            MembershipTier tier = MembershipTier.FromName(Profile.TierName);
            Gifts = rewards.Select(r => (r, r.CheckRedeem(tier, Profile.PointBalance))).ToList();
        }
    }

    /// <summary>Redeems a gift for the selected customer (Q10); the Domain refuses when it is not allowed.</summary>
    public IActionResult OnPostRedeem(int rewardId)
    {
        return DomainAction.Run(this, () =>
        {
            RewardRedemption r = _loyalty.Redeem(Khach ?? 0, rewardId, SampleHotelData.DemoEmployeeId, DateTime.Now);
            return $"Đã đổi quà {Fmt.RedemptionCode(r.Id)} · trừ {Fmt.Number(r.PointsSpent)} điểm. Hạng của khách không đổi.";
        });
    }

    /// <summary>Cancels a redemption: the points come back as a positive ledger line and the gift goes back to stock.</summary>
    public IActionResult OnPostCancelRedemption(int redemptionId)
    {
        return DomainAction.Run(this, () =>
        {
            _loyalty.CancelRedemption(redemptionId, DateTime.Now);
            return $"Đã hủy lượt đổi {Fmt.RedemptionCode(redemptionId)} · hoàn điểm cho khách.";
        });
    }

    /// <summary>Address of a button action: the current URL (customer, tab) plus the handler name.</summary>
    public string ActionUrl(string handler)
    {
        return QueryLinks.With(Request, ("handler", handler));
    }
}
