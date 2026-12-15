using HotelCRM.Domain.Customers;

namespace HotelCRM.BLL.Services;

/// <summary>The fields of the "Tạo chương trình" form of frm206 (BM7, head).</summary>
/// <param name="Name">Name of the campaign.</param>
/// <param name="Offer">Offer sent to the customers.</param>
/// <param name="StartDate">First day; the segment is evaluated for it.</param>
/// <param name="EndDate">Last day on which answers can be recorded.</param>
/// <param name="SegmentCode">Code of the chosen segment strategy.</param>
/// <param name="Channel">Channel the offer is sent through.</param>
public sealed record CampaignDraft(
    string Name,
    string Offer,
    DateTime StartDate,
    DateTime EndDate,
    string SegmentCode,
    ContactChannel Channel);
