namespace HotelCRM.Domain.Loyalty;

/// <summary>Storage of the point ledger (table <c>point_transactions</c>). Lines are only added, never changed.</summary>
public interface IPointLedgerRepository
{
    /// <summary>Id for a new ledger line.</summary>
    int NextId();

    /// <summary>Appends one line.</summary>
    void Add(PointTransaction transaction);
}
