using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Fakes;

/// <summary>A test sets the ledger and the balance it wants read back; an added line moves the balance.</summary>
internal sealed class FakePointTransactionRepository : IPointTransactionRepository
{
    public List<PointLedgerRow> Ledger { get; } = new();

    public int Balance { get; set; }

    public List<PointTransaction> Added { get; } = new();

    public int Add(PointTransaction transaction)
    {
        Added.Add(transaction);
        Balance += transaction.Points;
        return Added.Count;
    }

    public int GetBalance(int customerId)
    {
        return Balance;
    }

    public IReadOnlyList<PointLedgerRow> GetLedger(int customerId)
    {
        return Ledger;
    }
}
