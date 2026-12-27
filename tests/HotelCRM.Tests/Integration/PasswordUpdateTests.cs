using HotelCRM.BLL.Security;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.Domain.Common;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

public class PasswordUpdateTests
{
    [Theory]
    [InlineData("IsActive = 0")]
    [InlineData("PasswordHash = 'reset', Salt = 'new'")]
    [InlineData("Role = 'Manager', Phone = '0901234567'")]
    public void ChangePassword_StaleActor_PreservesConcurrentUpdate(string modification)
    {
        using var database = new TestDatabase();
        using var work = database.CreateUnitOfWork();
        var employees = new EmployeeRepository(work);
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        string salt = PasswordHasher.GenerateSalt();
        command.CommandText = "UPDATE employees SET PasswordHash = $hash, Salt = $salt WHERE Id = 3";
        command.Parameters.AddWithValue("$hash", PasswordHasher.Hash("TestCurrent1", salt));
        command.Parameters.AddWithValue("$salt", salt);
        command.ExecuteNonQuery();
        var actor = employees.FindById(3)!;
        string originalHash = actor.PasswordHash;
        command.CommandText = $"UPDATE employees SET {modification} WHERE Id = 3";
        command.ExecuteNonQuery();

        void Change() => new AuthService(employees).ChangePassword(actor, "TestCurrent1", "TestChanged2");
        if (modification.StartsWith("Role", StringComparison.Ordinal))
        {
            Change();
            var saved = employees.FindById(3)!;
            Assert.IsType<HotelCRM.Domain.Staff.Manager>(saved);
            Assert.Equal("0901234567", saved.Phone);
            Assert.True(PasswordHasher.Verify("TestChanged2", saved.PasswordHash, saved.Salt));
        }
        else
        {
            Assert.Throws<BusinessRuleException>(Change);
            Assert.Equal(originalHash, actor.PasswordHash);
            Assert.Equal(salt, actor.Salt);
            var saved = employees.FindById(3)!;
            if (modification.StartsWith("IsActive", StringComparison.Ordinal))
            {
                Assert.False(saved.IsActive);
                Assert.Equal(actor.PasswordHash, saved.PasswordHash);
            }
            else
            {
                Assert.Equal("reset", saved.PasswordHash);
                Assert.Equal("new", saved.Salt);
            }
        }
    }
}
