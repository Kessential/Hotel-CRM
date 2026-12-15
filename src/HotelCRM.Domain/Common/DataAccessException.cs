namespace HotelCRM.Domain.Common;

/// <summary>
/// Reading or writing the database failed. Only the DAL throws it, wrapping the original SQLite error.
/// Declared in the Domain so that the BLL and the GUI's ErrorHandler can recognise it without
/// referencing the DAL. It does not derive from <see cref="DomainException"/>: the user cannot fix
/// the cause, so the page shows a general message and the original error goes to the log.
/// </summary>
public sealed class DataAccessException : Exception
{
    /// <summary>Creates the exception around the original database error.</summary>
    public DataAccessException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
