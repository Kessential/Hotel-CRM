using HotelCRM.Domain.Campaigns;

namespace HotelCRM.Tests.Fakes;

/// <summary>A test lists in <see cref="Targets"/> the customers who are in some campaign.</summary>
internal sealed class FakeCampaignRepository : ICampaignRepository
{
    public HashSet<int> Targets { get; } = new();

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
        throw new NotSupportedException();
    }

    public Campaign? FindById(int id)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<CampaignTargetRow> GetTargets(int campaignId)
    {
        throw new NotSupportedException();
    }

    public int Add(Campaign campaign)
    {
        throw new NotSupportedException();
    }

    public void SaveResponse(int campaignId, CampaignTarget target)
    {
        throw new NotSupportedException();
    }
}
