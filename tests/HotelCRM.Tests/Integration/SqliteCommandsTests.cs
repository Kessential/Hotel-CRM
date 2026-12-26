using HotelCRM.DAL.Repositories;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// The two helpers every write of the TV1 repositories goes through, reached through a repository: a SQLite
/// error comes out as <see cref="DataAccessException"/> and keeps the original one for the log.
/// </summary>
public class SqliteCommandsTests
{
    [Fact]
    public void ExecuteInt32_SqliteRefuses_ThrowsDataAccessExceptionWithCause()
    {
        // Arrange
        using var database = new TestDatabase();
        using var unitOfWork = database.CreateUnitOfWork();
        var repository = new DepartmentRepository(unitOfWork);
        Department existing = repository.GetAll()[0];
        var duplicate = new Department(0, existing.Code, "Bộ phận trùng mã");

        // Act
        var error = Assert.Throws<DataAccessException>(() => repository.Add(duplicate));

        // Assert
        Assert.IsType<SqliteException>(error.InnerException);
    }

    [Fact]
    public void ExecuteWrite_SqliteRefuses_ThrowsDataAccessExceptionWithCause()
    {
        // Arrange
        using var database = new TestDatabase();
        using var unitOfWork = database.CreateUnitOfWork();
        var repository = new DepartmentRepository(unitOfWork);
        IReadOnlyList<Department> departments = repository.GetAll();
        departments[0].Rename(departments[1].Name);

        // Act
        var error = Assert.Throws<DataAccessException>(() => repository.Update(departments[0]));

        // Assert
        Assert.IsType<SqliteException>(error.InnerException);
    }
}
