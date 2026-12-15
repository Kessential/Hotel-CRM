using HotelCRM.Domain.Customers;

namespace HotelCRM.BLL.Services;

/// <summary>What <see cref="CampaignService.PreviewTargets"/> shows before a campaign is saved (UC10 step A3).</summary>
/// <param name="Customers">Members of the segment who may receive the offer.</param>
/// <param name="WithoutConsentCount">Members left out because they did not agree to receive offers.</param>
/// <param name="OpenComplaintCount">Other members left out because a complaint of theirs is still open.</param>
public sealed record CampaignPreview(
    IReadOnlyList<CustomerSegmentSource> Customers,
    int WithoutConsentCount,
    int OpenComplaintCount);
