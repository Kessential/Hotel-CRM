using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks the integration test infrastructure itself; not one of the four integration cases of PLAN 5.8.
/// If these fail, every integration test would fail for a reason that has nothing to do with its rule.
/// </summary>
public class TestDatabaseTests
{
    [Fact]
    public void Create_SchemaAndSeed_NoForeignKeyErrors()
    {
        // Arrange
        using var database = new TestDatabase();
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        // Lists every row whose foreign key points to a missing row; the seed of both members must give none.
        command.CommandText = "PRAGMA foreign_key_check;";

        // Act
        using SqliteDataReader reader = command.ExecuteReader();

        // Assert
        Assert.False(reader.Read());
    }

    [Fact]
    public void Dispose_AfterUnitOfWorkUsed_DeletesDatabaseFiles()
    {
        // Arrange
        var database = new TestDatabase();
        using (var unitOfWork = database.CreateUnitOfWork())
        {
            // Opens a connection and a transaction, as a real test would. Once it is disposed the file must
            // be free: with a pooled or forgotten connection, Dispose would throw IOException on Windows.
            unitOfWork.Execute(() => { });
        }

        // Act
        database.Dispose();

        // Assert
        Assert.False(File.Exists(database.FilePath));
        Assert.False(File.Exists(database.FilePath + "-wal"));
        Assert.False(File.Exists(database.FilePath + "-shm"));
    }
}
