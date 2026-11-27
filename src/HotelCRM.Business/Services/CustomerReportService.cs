using HotelCRM.Business.Reporting;
using HotelCRM.Business.Segments;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Customers.Queries;

namespace HotelCRM.Business.Services;

/// <summary>Use case UC11, reports R3 (customers by tier) and R4 (campaign results) of frm207.</summary>
public sealed class CustomerReportService
{
    private readonly ICustomerReportQuery _query;
    private readonly IReadOnlyList<ISegmentStrategy> _segments;

    /// <summary>
    /// Creates the service. <paramref name="segments"/> is the same list of strategies the campaign form uses;
    /// here it only turns a stored segment code into its name.
    /// </summary>
    public CustomerReportService(ICustomerReportQuery query, IReadOnlyList<ISegmentStrategy> segments)
    {
        _query = query;
        _segments = segments;
    }

    /// <summary>
    /// R3. Steps: 1. read the grouped rows; 2. add an empty row for every tier without customers, so the
    /// report always shows the whole ladder; 3. order from the lowest tier up.
    /// </summary>
    public IReadOnlyList<TierReportRow> GetTierReport()
    {
        Dictionary<string, TierReportRow> byTier = _query.GetTierReport().ToDictionary(r => r.TierName);
        List<TierReportRow> rows = new();
        for (MembershipTier? tier = new StandardTier(); tier is not null; tier = tier.Next())
        {
            rows.Add(byTier.GetValueOrDefault(tier.Name) ?? new TierReportRow(tier.Name, 0, 0m, 0, 0));
        }

        return rows;
    }

    /// <summary>
    /// R4. Steps: 1. read the counts per campaign; 2. name the segment from its strategy (the code itself when
    /// no strategy has it any more); 3. compute the response and booking rates.
    /// </summary>
    public IReadOnlyList<CampaignReportLine> GetCampaignReport()
    {
        return _query.GetCampaignReport()
            .Select(r => new CampaignReportLine(
                r.CampaignId,
                r.Name,
                _segments.FirstOrDefault(s => s.Code == r.SegmentCode)?.DisplayName ?? r.SegmentCode,
                r.StartDate,
                r.EndDate,
                r.Targets,
                r.Responses,
                r.Interested,
                r.Booked,
                Rate(r.Responses, r.Targets),
                Rate(r.Booked, r.Targets)))
            .ToList();
    }

    private static decimal Rate(int part, int whole)
    {
        return whole == 0 ? 0m : (decimal)part / whole;
    }
}
