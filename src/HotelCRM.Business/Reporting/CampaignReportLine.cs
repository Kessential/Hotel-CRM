namespace HotelCRM.Business.Reporting;

/// <summary>R4 line as shown: the counts of the query plus the segment name and the two rates (0 to 1).</summary>
/// <param name="ResponseRate">Responses / targets; 0 when there are no targets.</param>
/// <param name="BookingRate">Booked / targets; 0 when there are no targets.</param>
public sealed record CampaignReportLine(
    int CampaignId,
    string Name,
    string SegmentName,
    DateTime StartDate,
    DateTime EndDate,
    int Targets,
    int Responses,
    int Interested,
    int Booked,
    decimal ResponseRate,
    decimal BookingRate);
