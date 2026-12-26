using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>Checks how <see cref="DatabaseInitializer"/> creates the database file on the first start.</summary>
public class DatabaseInitializerTests
{
    // The race depends on timing, so one round could pass by luck on code that has it.
    private const int Rounds = 20;

    [Fact]
    public async Task CreateIfMissing_TwoConcurrentStarts_KeepOneCompleteDatabase()
    {
        for (int round = 0; round < Rounds; round++)
        {
            // Arrange
            DirectoryInfo directory = Directory.CreateTempSubdirectory("hotelcrm-test-");
            string path = Path.Combine(directory.FullName, "hotel.db");
            using var start = new Barrier(2);
            void Initialize()
            {
                start.SignalAndWait();
                DatabaseInitializer.CreateIfMissing(
                    path, TestDatabase.ScriptPath("schema.sql"), TestDatabase.ScriptPath("seed.sql"));
            }

            try
            {
                // Act
                await Task.WhenAll(Task.Run(Initialize), Task.Run(Initialize));

                // Assert: only hotel.db is left (no temporary, -wal or -shm file), complete and in WAL mode.
                Assert.Equal("hotel.db", Assert.Single(directory.GetFiles()).Name);
                Assert.Equal(40L, ReadScalar(path, "SELECT COUNT(*) FROM tickets;"));
                Assert.Equal("wal", ReadScalar(path, "PRAGMA journal_mode;"));
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }
    }

    [Fact]
    public void CreateIfMissing_WalLeftByDeletedDatabase_CreatesFreshDatabase()
    {
        // Arrange: what an app that was killed leaves behind when hotel.db alone is then deleted.
        DirectoryInfo directory = Directory.CreateTempSubdirectory("hotelcrm-test-");
        string path = Path.Combine(directory.FullName, "hotel.db");
        string[] scripts = [TestDatabase.ScriptPath("schema.sql"), TestDatabase.ScriptPath("seed.sql")];

        try
        {
            DatabaseInitializer.CreateIfMissing(path, scripts);
            using (var connection = new SqliteConnection($"Data Source={path};Mode=ReadWrite;Pooling=False"))
            {
                connection.Open();
                using SqliteCommand command = connection.CreateCommand();
                command.CommandText = "UPDATE departments SET Name = 'Old ' || Id;";
                command.ExecuteNonQuery();
                // Copied while the connection is open: closing it would checkpoint and remove the file.
                File.Copy(path + "-wal", path + ".saved");
            }

            File.Delete(path);
            File.Move(path + ".saved", path + "-wal", overwrite: true);

            // Act
            DatabaseInitializer.CreateIfMissing(path, scripts);

            // Assert
            Assert.Equal(0L, ReadScalar(path, "SELECT COUNT(*) FROM departments WHERE Name LIKE 'Old %';"));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void CreateIfMissing_FailingScript_LeavesNoFile()
    {
        // Arrange
        DirectoryInfo directory = Directory.CreateTempSubdirectory("hotelcrm-test-");
        DirectoryInfo scripts = Directory.CreateTempSubdirectory("hotelcrm-test-");
        string path = Path.Combine(directory.FullName, "hotel.db");
        string script = Path.Combine(scripts.FullName, "broken.sql");
        File.WriteAllText(script, "CREATE TABLE demo (Id INTEGER); INSERT INTO missing VALUES (1);");

        try
        {
            // Act
            var error = Assert.Throws<DataAccessException>(() => DatabaseInitializer.CreateIfMissing(path, script));

            // Assert
            Assert.IsType<SqliteException>(error.InnerException);
            Assert.Empty(directory.GetFiles());
        }
        finally
        {
            directory.Delete(recursive: true);
            scripts.Delete(recursive: true);
        }
    }

    private static object? ReadScalar(string databasePath, string sql)
    {
        // Pooling=False: the file is closed when this returns, so the directory can be deleted.
        using var connection = new SqliteConnection($"Data Source={databasePath};Mode=ReadWrite;Pooling=False");
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
