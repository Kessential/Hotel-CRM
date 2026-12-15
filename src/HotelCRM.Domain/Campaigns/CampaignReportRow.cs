namespace HotelCRM.Domain.Campaigns;

/// <summary>One row of report R4 (effect of the care campaigns, frm207).</summary>
/// <param name="Id">Campaign Id.</param>
/// <param name="Name">Name of the campaign.</param>
/// <param name="SegmentCode">Code of the segment strategy; the page shows its display name.</param>
/// <param name="StartDate">First day of the campaign.</param>
/// <param name="EndDate">Last day of the campaign.</param>
/// <param name="TargetCount">Customers on the list.</param>
/// <param name="ResponseCount">Customers who gave any answer, Declined included.</param>
/// <param name="InterestedCount">Customers whose answer is Interested.</param>
/// <param name="BookedCount">Customers whose answer is Booked.</param>
public sealed record CampaignReportRow(
    int Id,
    string Name,
    string SegmentCode,
    DateTime StartDate,
    DateTime EndDate,
    int TargetCount,
    int ResponseCount,
    int InterestedCount,
    int BookedCount)
{
    /// <summary>Any answer over all targets, from 0 to 1 (same definition as <see cref="Campaign.ResponseRate"/>); 0 for an empty list.</summary>
    public decimal ResponseRate => Rate(ResponseCount);

    /// <summary>Booked answers over all targets, from 0 to 1; 0 for an empty list.</summary>
    public decimal BookingRate => Rate(BookedCount);

    private decimal Rate(int count)
    {
        return TargetCount == 0 ? 0m : (decimal)count / TargetCount;
    }
}
