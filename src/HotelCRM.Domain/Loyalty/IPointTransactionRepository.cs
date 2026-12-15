namespace HotelCRM.Domain.Loyalty;

/// <summary>
/// The point ledger in <c>point_transactions</c>: one line per change, only ever added. Implemented by the DAL
/// (<c>PointTransactionRepository</c>). The balance is not stored anywhere; it is the sum of the lines.
/// </summary>
public interface IPointTransactionRepository
{
    /// <summary>
    /// Saves a new ledger line and returns the Id SQLite gave it; <see cref="PointTransaction.Id"/> is ignored. Used at
    /// check-out (Q9), on a redemption and its cancellation (Q10), and by <c>GoodwillPointsObserver</c> (Q12).
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">
    /// The row could not be written, for example a booking or a ticket that already earned its points.
    /// </exception>
    int Add(PointTransaction transaction);

    /// <summary>Q10 lookup: the point balance of a customer, the sum of every ledger line; 0 when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    int GetBalance(int customerId);

    /// <summary>Every ledger line of one customer, newest first, each with the balance right after it.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<PointLedgerRow> GetLedger(int customerId);
}
