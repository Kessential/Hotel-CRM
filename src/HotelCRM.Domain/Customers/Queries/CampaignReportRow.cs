namespace HotelCRM.Domain.Customers.Queries;

/// <summary>R4: counts of one campaign, read from <c>campaign_targets</c> in one grouped query.</summary>
/// <param name="Targets">Customers who received the offer.</param>
/// <param name="Responses">Targets with any answer, Declined included.</param>
/// <param name="Interested">Targets whose answer is Interested.</param>
/// <param name="Booked">Targets whose answer is Booked.</param>
public sealed record CampaignReportRow(
    int CampaignId,
    string Name,
    string SegmentCode,
    DateTime StartDate,
    DateTime EndDate,
    int Targets,
    int Responses,
    int Interested,
    int Booked);
