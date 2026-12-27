using HotelCRM.Domain.Common;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Sqlite;

/// <summary>
/// Runs a command a repository has prepared and turns <see cref="SqliteException"/> into
/// <see cref="DataAccessException"/>. The repository gives the message the user sees. The command already
/// carries the open transaction of its <see cref="UnitOfWork"/>, which alone commits or rolls back.
/// </summary>
internal static class SqliteCommands
{
    /// <summary>Returns the first column of the first row: a new Id, a count or an EXISTS flag.</summary>
    /// <exception cref="DataAccessException">SQLite refused the command; the cause is the inner exception.</exception>
    internal static int ExecuteInt32(this SqliteCommand command, string errorMessage)
    {
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException(errorMessage, exception);
        }
    }

    /// <summary>Returns the number of rows affected by a write.</summary>
    /// <exception cref="DataAccessException">SQLite refused the command; the cause is the inner exception.</exception>
    internal static int ExecuteWrite(this SqliteCommand command, string errorMessage)
    {
        try
        {
            return command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException(errorMessage, exception);
        }
    }
}
