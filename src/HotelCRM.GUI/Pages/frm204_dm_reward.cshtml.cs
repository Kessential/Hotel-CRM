using HotelCRM.Business.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Loyalty;
using HotelCRM.GUI.Inputs;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// frm204 "Danh mục quà" (F7.1, UC09): the reward catalogue, a single-table list. Add and edit share one modal
/// form; "Thêm quà" (<c>?add=true</c>) and "Sửa" (<c>?edit=id</c>) reload the page so the server opens the form
/// empty or filled, without client-side code.
/// </summary>
public sealed class frm204_dm_rewardModel : PageModel
{
    private readonly LoyaltyService _loyalty;

    /// <summary>The service comes from Program.cs (Composition Root).</summary>
    public frm204_dm_rewardModel(LoyaltyService loyalty)
    {
        _loyalty = loyalty;
    }

    /// <summary>Opens the empty form to add a gift.</summary>
    [BindProperty(SupportsGet = true)]
    public bool Add { get; set; }

    /// <summary>Gift to edit; opens the form filled in.</summary>
    [BindProperty(SupportsGet = true)]
    public int? Edit { get; set; }

    /// <summary>Fields of the gift form.</summary>
    [BindProperty]
    public RewardInput Input { get; set; } = new();

    /// <summary>The catalogue, cheapest first.</summary>
    public IReadOnlyList<Reward> Rewards { get; private set; } = [];

    /// <summary>Opens the form on load: an edit link, or the form came back with errors.</summary>
    public bool OpenForm { get; private set; }

    /// <summary>Shows the catalogue; with <see cref="Add"/> the empty form, with <see cref="Edit"/> the form filled with that gift.</summary>
    public void OnGet()
    {
        Rewards = _loyalty.GetRewards();
        OpenForm = Add;
        if (Rewards.FirstOrDefault(r => r.Id == Edit) is { } reward)
        {
            Input = new RewardInput
            {
                RewardId = reward.Id,
                Name = reward.Name,
                PointsCost = reward.PointsCost,
                MinTier = reward.MinTier.Name,
                Quantity = reward.Quantity,
                IsActive = reward.IsActive,
            };
            OpenForm = true;
        }
    }

    /// <summary>
    /// Adds or updates a gift. Invalid fields or a Domain refusal show the form again with the message;
    /// success goes back to the list with a toast.
    /// </summary>
    public IActionResult OnPostSave()
    {
        if (!Labels.Tiers().Any(t => t.Name == Input.MinTier))
        {
            ModelState.AddModelError("Input.MinTier", "Chọn hạng tối thiểu trong danh sách.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                if (Input.RewardId is int id)
                {
                    _loyalty.UpdateReward(id, Input.Name!, Input.PointsCost!.Value, Input.MinTier!, Input.Quantity!.Value, Input.IsActive);
                    TempData[ToastKeys.Success] = $"Đã lưu quà “{Input.Name!.Trim()}”.";
                }
                else
                {
                    Reward added = _loyalty.AddReward(Input.Name!, Input.PointsCost!.Value, Input.MinTier!, Input.Quantity!.Value, Input.IsActive);
                    TempData[ToastKeys.Success] = $"Đã thêm quà “{added.Name}” (mã Q{added.Id:00}).";
                }

                return RedirectToPage();
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        Rewards = _loyalty.GetRewards();
        OpenForm = true;
        return Page();
    }
}
