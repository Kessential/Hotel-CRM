using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Sqlite;

/// <summary>
/// One SQLite connection and at most one open transaction, shared by every repository of one web
/// request (Program.cs registers it per request). The connection is opened on first use and closed
/// at the end of the request. A nested <see cref="Execute{T}"/> joins the transaction that is already
/// open, so a service that calls another service still commits or rolls back everything once.
/// </summary>
public sealed class UnitOfWork : IUnitOfWork, IDisposable
{
    // Run on every new connection: SQLite keeps neither setting in the file.
    // foreign_keys is off by default; busy_timeout makes a writer wait up to 5 s for another request's
    // write lock instead of failing at once with "database is locked".
    private const string ConnectionPragmas = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";

    private readonly string _connectionString;
    private SqliteConnection? _connection;
    private SqliteTransaction? _transaction;

    /// <summary>Keeps the connection string; nothing is opened until a repository needs the database.</summary>
    public UnitOfWork(string connectionString)
    {
        _connectionString = connectionString;
    }

    /// <inheritdoc />
    public void Execute(Action work)
    {
        Execute<object?>(() =>
        {
            work();
            return null;
        });
    }

    /// <inheritdoc />
    public T Execute<T>(Func<T> work)
    {
        // Nested call: run inside the outer transaction. An exception goes up to the outer call,
        // which rolls back the work of both levels.
        if (_transaction is not null)
        {
            return work();
        }

        SqliteTransaction transaction = BeginTransaction();
        _transaction = transaction;
        try
        {
            T result = work();
            Commit(transaction);
            return result;
        }
        catch (Exception failure)
        {
            try
            {
                transaction.Rollback();
            }
            catch (Exception rollbackFailure)
            {
                // The rollback itself failed (I/O error, connection lost), so what the file holds is unknown. Both
                // errors go into the log through the inner exception; the user sees the database message.
                throw new DataAccessException(
                    "Không hủy được giao dịch với cơ sở dữ liệu.", new AggregateException(failure, rollbackFailure));
            }

            throw;
        }
        finally
        {
            transaction.Dispose();
            _transaction = null;
        }
    }

    /// <summary>
    /// Creates a command on this request's connection and attaches the open transaction, if any
    /// (Microsoft.Data.Sqlite refuses a command without it while a transaction is open). Used by the
    /// repositories of the DAL, which must catch <see cref="SqliteException"/> when they run it.
    /// </summary>
    /// <exception cref="DataAccessException">The database could not be opened.</exception>
    internal SqliteCommand CreateCommand(string sql)
    {
        SqliteCommand command = GetConnection().CreateCommand();
        command.CommandText = sql;
        command.Transaction = _transaction;
        return command;
    }

    /// <summary>
    /// Closes the connection at the end of the request. A transaction still open here was not
    /// committed, so disposing it rolls it back.
    /// </summary>
    public void Dispose()
    {
        _transaction?.Dispose();
        _transaction = null;
        _connection?.Dispose();
        _connection = null;
    }

    private SqliteConnection GetConnection()
    {
        if (_connection is not null)
        {
            return _connection;
        }

        var connection = new SqliteConnection(_connectionString);
        try
        {
            connection.Open();
            using SqliteCommand pragmas = connection.CreateCommand();
            pragmas.CommandText = ConnectionPragmas;
            pragmas.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            connection.Dispose();
            throw new DataAccessException("Không mở được cơ sở dữ liệu.", exception);
        }

        _connection = connection;
        return connection;
    }

    private SqliteTransaction BeginTransaction()
    {
        try
        {
            // BEGIN IMMEDIATE: take the write lock at the start (waiting up to busy_timeout), so two
            // requests never both read and then fail when one of them tries to write.
            return GetConnection().BeginTransaction(deferred: false);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không bắt đầu được giao dịch với cơ sở dữ liệu.", exception);
        }
    }

    private static void Commit(SqliteTransaction transaction)
    {
        try
        {
            transaction.Commit();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lưu được thay đổi vào cơ sở dữ liệu.", exception);
        }
    }
}
