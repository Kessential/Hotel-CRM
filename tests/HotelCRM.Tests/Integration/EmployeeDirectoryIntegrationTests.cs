using HotelCRM.BLL.Queries;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of <see cref="EmployeeDirectory"/> on the employee repository and a temporary database with the
/// seed (P3-M6); not one of the four integration cases of PLAN 5.8. Names from the <c>[TV1]</c> block of
/// <c>Database/seed.sql</c>: 2 Trần Thị Mai, 4 Nguyễn Văn An, 9 Vũ Đăng Khoa (locked); the seed has no Id 99.
/// </summary>
public class EmployeeDirectoryIntegrationTests
{
    [Fact]
    public void GetNames_SeedIdsWithLockedRepeatedAndUnknown_NamesEveryKnownEmployeeOnce()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyDictionary<int, string> names = NewDirectory(unitOfWork).GetNames([4, 9, 2, 99, 4]);

        // Assert: the locked 9 is named (old rows point to him), the unknown 99 is left out, 4 appears once.
        Assert.Equal(
            new Dictionary<int, string>
            {
                [2] = "Trần Thị Mai",
                [4] = "Nguyễn Văn An",
                [9] = "Vũ Đăng Khoa",
            },
            names);
    }

    [Fact]
    public void GetNames_EmptyList_ReturnsEmptyWithoutQuery()
    {
        // Arrange: the database file does not exist, so any query would throw.
        using UnitOfWork unitOfWork = CustomerCareTestRows.NewUnitOfWorkWithoutDatabase();

        // Act
        IReadOnlyDictionary<int, string> names = NewDirectory(unitOfWork).GetNames([]);

        // Assert
        Assert.Empty(names);
    }

    private static IEmployeeDirectory NewDirectory(UnitOfWork unitOfWork)
    {
        return new EmployeeDirectory(new EmployeeRepository(unitOfWork));
    }
}
