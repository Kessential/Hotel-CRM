namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// One connection and one transaction for a whole operation. Implemented by TV1 (UnitOfWork, DAL/Sqlite); one per request.
/// A nested call joins the outer transaction: only the outermost call commits or rolls back.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Runs <paramref name="work"/> in the transaction; on any exception rolls back and rethrows the same exception.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">
    /// SQLite failed to begin or commit; or the rollback failed, with the error of the work and that of the rollback inside.
    /// </exception>
    void Execute(Action work);

    /// <inheritdoc cref="Execute(Action)"/>
    T Execute<T>(Func<T> work);
}
