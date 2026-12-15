using HotelCRM.Domain.Campaigns;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Campaigns kept in memory. A test lists in <see cref="Targets"/> the customers who are in some campaign (Q13).
/// </summary>
internal sealed class FakeCampaignRepository : ICampaignRepository
{
    private readonly Dictionary<int, Campaign> _campaigns = new();

    public HashSet<int> Targets { get; } = new();

    public List<Campaign> Added { get; } = new();

    public List<(int CampaignId, CampaignTarget Target)> Responses { get; } = new();

    public List<CampaignTargetRow> TargetRows { get; } = new();

    public List<CampaignReportRow> ReportRows { get; } = new();

    public List<(DateTime? From, DateTime? To)> ReportRanges { get; } = new();

    public void Put(Campaign campaign)
    {
        _campaigns[campaign.Id] = campaign;
    }

    public bool IsTargetOfAny(int customerId)
    {
        return Targets.Contains(customerId);
    }

    public IReadOnlyList<CampaignRow> GetAll()
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<CampaignReportRow> GetReport(DateTime? from, DateTime? to)
    {
        ReportRanges.Add((from, to));
        return ReportRows;
    }

    public Campaign? FindById(int id)
    {
        return _campaigns.GetValueOrDefault(id);
    }

    public IReadOnlyList<CampaignTargetRow> GetTargets(int campaignId)
    {
        return TargetRows;
    }

    public int Add(Campaign campaign)
    {
        Added.Add(campaign);
        return 100 + Added.Count;
    }

    public void SaveResponse(int campaignId, CampaignTarget target)
    {
        Responses.Add((campaignId, target));
    }
}
