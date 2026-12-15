using HotelCRM.DAL.Sqlite;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// A temporary SQLite database for one integration test, built from the same scripts as the app
/// (<c>Database/schema.sql</c>, <c>seed.sql</c>) by <see cref="DatabaseInitializer.Create"/>, never from
/// the app's <c>hotel.db</c>. Each instance has its own file, so tests can run in parallel and cannot see
/// each other's writes. Use it with <c>using</c>: disposing deletes the file.
/// </summary>
internal sealed class TestDatabase : IDisposable
{
    /// <summary>Creates a database with the schema and the sample data, as the app starts with.</summary>
    public TestDatabase()
        : this(ScriptPath("schema.sql"), ScriptPath("seed.sql"))
    {
    }

    /// <summary>
    /// Creates a database from the given scripts, run in this order, e.g. <c>schema.sql</c> and a data
    /// set of the test's own instead of <c>seed.sql</c> (TC1-13).
    /// </summary>
    public TestDatabase(params string[] scriptPaths)
    {
        FilePath = Path.Combine(Path.GetTempPath(), $"hotelcrm-test-{Guid.NewGuid():N}.db");
        DatabaseInitializer.Create(FilePath, scriptPaths);

        // Pooling=False, unlike the app: a disposed connection really closes the file, so Dispose can
        // delete it. With pooling the test would have to clear every pool of the process, which would
        // also close the connections of other tests running in parallel.
        ConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = FilePath,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false,
        }.ToString();
    }

    /// <summary>Path of the temporary <c>.db</c> file.</summary>
    public string FilePath { get; }

    /// <summary>Connection string to this database, for a <see cref="UnitOfWork"/> or a direct check.</summary>
    public string ConnectionString { get; }

    /// <summary>
    /// Path of a script copied next to the test assembly: <c>Database/*.sql</c> of the repository
    /// (HotelCRM.Tests.csproj), or a test data file placed in the same folder.
    /// </summary>
    public static string ScriptPath(string fileName)
    {
        return Path.Combine(AppContext.BaseDirectory, "Database", fileName);
    }

    /// <summary>
    /// A new unit of work on this database, as the app makes one per request. The test disposes it
    /// (<c>using</c>) before the database, so the file is closed when it is deleted.
    /// </summary>
    public UnitOfWork CreateUnitOfWork()
    {
        return new UnitOfWork(ConnectionString);
    }

    /// <summary>
    /// Deletes the database file and the <c>-wal</c>, <c>-shm</c> files SQLite keeps next to it in WAL mode.
    /// Fails (IOException) if a connection is still open: a test that forgot to dispose its unit of work.
    /// </summary>
    public void Dispose()
    {
        foreach (string suffix in new[] { "", "-wal", "-shm" })
        {
            File.Delete(FilePath + suffix);
        }
    }
}
