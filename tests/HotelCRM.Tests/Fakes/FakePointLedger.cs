using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Fakes;

/// <summary>Point ledger kept in a list; the balance is the sum of the lines, as in the SQL version.</summary>
internal sealed class FakePointLedger : IPointLedgerRepository
{
    public List<PointTransaction> Lines { get; } = new();

    public int GetBalance(int customerId)
    {
        return Lines.Where(l => l.CustomerId == customerId).Sum(l => l.Points);
    }

    public int NextId()
    {
        return Lines.Count + 1;
    }

    public void Add(PointTransaction transaction)
    {
        Lines.Add(transaction);
    }
}
