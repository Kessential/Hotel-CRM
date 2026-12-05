using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Fakes;

/// <summary>A test sets the ledger and the balance it wants read back.</summary>
internal sealed class FakePointTransactionRepository : IPointTransactionRepository
{
    public List<PointLedgerRow> Ledger { get; } = new();

    public int Balance { get; set; }

    public int Add(PointTransaction transaction)
    {
        throw new NotSupportedException();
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
