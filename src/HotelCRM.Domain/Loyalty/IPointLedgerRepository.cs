namespace HotelCRM.Domain.Loyalty;

/// <summary>Storage of the point ledger (table <c>point_transactions</c>). Lines are only added, never changed.</summary>
public interface IPointLedgerRepository
{
    /// <summary>Q10: points the customer can still spend: the sum of every line, spent points included.</summary>
    int GetBalance(int customerId);

    /// <summary>Id for a new ledger line.</summary>
    int NextId();

    /// <summary>Appends one line.</summary>
    void Add(PointTransaction transaction);
}
