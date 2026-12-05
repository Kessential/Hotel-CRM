using HotelCRM.Domain.Campaigns;

namespace HotelCRM.BLL.Services;

/// <summary>What the detail page of frm206 shows about one campaign.</summary>
/// <param name="Campaign">The campaign; it gives the response rate and whether it is over.</param>
/// <param name="Targets">The target list, ordered by customer name.</param>
public sealed record CampaignDetail(Campaign Campaign, IReadOnlyList<CampaignTargetDetail> Targets);
