using HotelCRM.Domain.Campaigns;

namespace HotelCRM.BLL.Services;

/// <summary>One line of the target list with the name behind its "Người ghi" column.</summary>
/// <param name="Target">The stored line.</param>
/// <param name="RecordedByName">Employee who recorded the answer; null while there is none.</param>
public sealed record CampaignTargetDetail(CampaignTargetRow Target, string? RecordedByName);
