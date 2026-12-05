using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Fakes;

/// <summary>Redemptions kept in memory; a new one gets its Id here, as SQLite does.</summary>
internal sealed class FakeRewardRedemptionRepository : IRewardRedemptionRepository
{
    private readonly Dictionary<int, RewardRedemption> _redemptions = new();

    public List<int> Updated { get; } = new();

    public int Count => _redemptions.Count;

    public RewardRedemption? FindById(int id)
    {
        return _redemptions.GetValueOrDefault(id);
    }

    public int Add(RewardRedemption redemption)
    {
        int id = _redemptions.Count + 1;
        _redemptions[id] = RewardRedemption.Restore(
            id, redemption.CustomerId, redemption.RewardId, redemption.PointsSpent, redemption.RedeemedAt,
            redemption.ProcessedById, redemption.Status);
        return id;
    }

    public void Update(RewardRedemption redemption)
    {
        Updated.Add(redemption.Id);
        _redemptions[redemption.Id] = redemption;
    }

    public IReadOnlyList<RedemptionRow> GetByCustomer(int customerId)
    {
        return _redemptions.Values
            .Where(item => item.CustomerId == customerId)
            .Select(item => new RedemptionRow(
                item.Id, item.RedeemedAt, item.RewardId, string.Empty, item.PointsSpent, item.Status))
            .ToList();
    }
}
