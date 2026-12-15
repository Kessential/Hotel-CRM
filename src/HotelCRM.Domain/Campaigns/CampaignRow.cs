namespace HotelCRM.Domain.Campaigns;

/// <summary>One row of the campaign list of frm206, with its target and answer counts.</summary>
/// <param name="Id">Campaign Id.</param>
/// <param name="Name">Name of the campaign.</param>
/// <param name="SegmentCode">Code of the segment strategy; the page shows the strategy's display name.</param>
/// <param name="StartDate">First day of the campaign.</param>
/// <param name="EndDate">Last day on which answers can be recorded.</param>
/// <param name="TargetCount">Number of customers on the list.</param>
/// <param name="ResponseCount">Number of customers who gave any answer, Declined included.</param>
public sealed record CampaignRow(
    int Id,
    string Name,
    string SegmentCode,
    DateTime StartDate,
    DateTime EndDate,
    int TargetCount,
    int ResponseCount)
{
    /// <summary>
    /// "Tỷ lệ phản hồi" from the counts, with the same definition as <see cref="Campaign.ResponseRate"/>: any answer
    /// over all targets, from 0 to 1; 0 when the list is empty.
    /// </summary>
    public decimal ResponseRate => TargetCount == 0 ? 0m : (decimal)ResponseCount / TargetCount;

    /// <summary>Whether the campaign is over at <paramref name="now"/>, as <see cref="Campaign.IsEnded"/> decides.</summary>
    public bool IsEnded(DateTime now)
    {
        return now.Date > EndDate;
    }
}
