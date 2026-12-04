using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Surveys;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of the two catalog repositories of TV1, <see cref="SurveyCriterionRepository"/> and
/// <see cref="DepartmentRepository"/>, on the seeded temporary database (P3-M3); not one of the four
/// integration cases of PLAN 5.8.
/// </summary>
public class CatalogRepositoryTests
{
    [Fact]
    public void GetActive_OneCriterionRetired_ReturnsTheOthersInOrder()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.Run(database, "UPDATE survey_criteria SET IsActive = 0 WHERE Id = 4;");
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new SurveyCriterionRepository(unitOfWork);

        // Act
        IReadOnlyList<SurveyCriterion> active = repository.GetActive();

        // Assert
        Assert.Equal(
            ["Sạch sẽ", "Thái độ phục vụ", "Tiện nghi phòng", "Giá trị so với giá tiền"],
            active.Select(criterion => criterion.Name));
    }

    [Fact]
    public void FindByCode_SeededCode_ReturnsDepartment()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new DepartmentRepository(unitOfWork);

        // Act
        Department? department = repository.FindByCode("ENG");

        // Assert
        Assert.Equal("Kỹ thuật", department?.Name);
    }
}
