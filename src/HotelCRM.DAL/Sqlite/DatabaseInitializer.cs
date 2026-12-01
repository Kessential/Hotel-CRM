using HotelCRM.Domain.Common;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Sqlite;

/// <summary>
/// Creates the SQLite database file from SQL scripts (<c>Database/schema.sql</c>, then <c>seed.sql</c>).
/// The app calls <see cref="CreateIfMissing"/> at start-up; integration tests call <see cref="Create"/>
/// on a temporary path, with the scripts they need.
/// </summary>
public static class DatabaseInitializer
{
    /// <summary>
    /// Creates the database only when the file does not exist yet, so the data entered by users is
    /// kept between runs. Deleting the file and starting the app again gives a fresh sample database.
    /// </summary>
    /// <param name="databasePath">Path of the <c>.db</c> file.</param>
    /// <param name="scriptPaths">SQL scripts run in this order.</param>
    /// <exception cref="DataAccessException">A script failed; the half-made file has been deleted.</exception>
    /// <exception cref="IOException">A script file cannot be read; no database file is created.</exception>
    public static void CreateIfMissing(string databasePath, params string[] scriptPaths)
    {
        if (File.Exists(databasePath))
        {
            return;
        }

        Build(databasePath, scriptPaths);
    }

    /// <summary>
    /// Deletes the database (with its <c>-wal</c> and <c>-shm</c> files) if it exists and creates it
    /// again. Only for tests, on a temporary path. Callers that opened pooled connections to the old file
    /// call <see cref="SqliteConnection.ClearAllPools"/> first, otherwise the file may still be locked.
    /// </summary>
    /// <inheritdoc cref="CreateIfMissing" path="/param"/>
    /// <inheritdoc cref="CreateIfMissing" path="/exception"/>
    public static void Create(string databasePath, params string[] scriptPaths)
    {
        DeleteFiles(databasePath);
        Build(databasePath, scriptPaths);
    }

    private static void Build(string databasePath, string[] scriptPaths)
    {
        // Read every script before the file exists: a missing script leaves nothing to clean up.
        string[] scripts = scriptPaths.Select(File.ReadAllText).ToArray();

        // Pooling=False: the file is really closed when the connection is disposed, so it can be deleted
        // right after a failure (on Windows a pooled connection would keep it locked).
        string connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        }.ToString();

        try
        {
            using var connection = new SqliteConnection(connectionString);
            connection.Open();

            // Both pragmas must run outside a transaction. WAL is stored in the file, so it is set once
            // here; foreign_keys is needed on this connection for defer_foreign_keys to mean anything.
            Run(connection, null, "PRAGMA journal_mode = WAL; PRAGMA foreign_keys = ON;");

            using SqliteTransaction transaction = connection.BeginTransaction();
            // Foreign keys are checked at COMMIT instead of row by row, so the [TV1] and [TV2] blocks of
            // the scripts may insert rows that point to each other in any order.
            Run(connection, transaction, "PRAGMA defer_foreign_keys = ON;");
            foreach (string script in scripts)
            {
                Run(connection, transaction, script);
            }

            transaction.Commit();
        }
        catch (SqliteException exception)
        {
            DeleteFiles(databasePath);
            throw new DataAccessException($"Không tạo được cơ sở dữ liệu {databasePath}.", exception);
        }
    }

    private static void Run(SqliteConnection connection, SqliteTransaction? transaction, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static void DeleteFiles(string databasePath)
    {
        File.Delete(databasePath);
        File.Delete(databasePath + "-wal");
        File.Delete(databasePath + "-shm");
    }
}
