using HotelCRM.BLL.Queries;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="CustomerDirectory"/>, the class TV1's ticket subsystem uses in place of
/// <c>FakeCustomerDirectory</c>, on the seeded temporary database (P3, TV2); not one of the four integration
/// cases of PLAN 5.8. Expected values are read by hand from the [TV2] block of seed.sql.
/// </summary>
public class CustomerDirectoryTests
{
    [Fact]
    public void Search_KeywordMatchingMoreThanTwenty_ReturnsTwenty()
    {
        // Arrange: 25 of the 30 seeded customers have a gmail.com address; spaces around the keyword are trimmed.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var directory = new CustomerDirectory(new CustomerRepository(unitOfWork));

        // Act
        IReadOnlyList<CustomerSummary> found = directory.Search("  gmail ");

        // Assert
        Assert.Equal(20, found.Count);
    }

    [Fact]
    public void FindIds_KeywordMatchingMoreThanTwenty_ReturnsAllWithNoLimit()
    {
        // Arrange: the same 25 gmail.com customers.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var directory = new CustomerDirectory(new CustomerRepository(unitOfWork));

        // Act
        IReadOnlyCollection<int> ids = directory.FindIds("gmail");

        // Assert
        Assert.Equal(25, ids.Count);
    }

    [Fact]
    public void Search_BlankKeyword_ReturnsEmpty()
    {
        // Arrange: a blank keyword would match every customer if it reached LIKE '%%'.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var directory = new CustomerDirectory(new CustomerRepository(unitOfWork));

        // Act
        IReadOnlyList<CustomerSummary> found = directory.Search("   ");

        // Assert
        Assert.Empty(found);
    }

    [Fact]
    public void FindIds_BlankKeyword_ReturnsEmpty()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var directory = new CustomerDirectory(new CustomerRepository(unitOfWork));

        // Act
        IReadOnlyCollection<int> ids = directory.FindIds(" ");

        // Assert
        Assert.Empty(ids);
    }

    [Fact]
    public void GetSummary_SeededCustomer_ReturnsNamePhoneAndTier()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var directory = new CustomerDirectory(new CustomerRepository(unitOfWork));

        // Act
        CustomerSummary summary = directory.GetSummary(2);

        // Assert
        Assert.Equal(new CustomerSummary(2, "Kim Min-jun", "0918236547", "VIP"), summary);
    }

    [Theory]
    [InlineData(2, 0.5, 2)]   // VIP
    [InlineData(4, 0.75, 1)]  // Gold
    [InlineData(6, 0.9, 0)]   // Silver
    [InlineData(7, 1.0, 0)]   // Standard
    public void GetSlaProfile_EachTier_ReturnsItsFactorAndBoost(int customerId, double slaFactor, int priorityBoost)
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var directory = new CustomerDirectory(new CustomerRepository(unitOfWork));

        // Act
        CustomerSlaProfile profile = directory.GetSlaProfile(customerId);

        // Assert
        Assert.Equal(new CustomerSlaProfile(slaFactor, priorityBoost), profile);
    }

    [Fact]
    public void GetSlaProfile_UnknownCustomer_ThrowsNotFound()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var directory = new CustomerDirectory(new CustomerRepository(unitOfWork));

        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => directory.GetSlaProfile(999));

        // Assert
        Assert.Equal("Không tìm thấy khách hàng 999.", exception.Message);
    }

    [Fact]
    public void GetSummaries_KnownAndUnknownIds_ReturnsKnownOnesKeyedById()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var directory = new CustomerDirectory(new CustomerRepository(unitOfWork));

        // Act
        IReadOnlyDictionary<int, CustomerSummary> summaries = directory.GetSummaries([6, 999, 4]);

        // Assert
        Assert.Equal([4, 6], summaries.Keys.Order());
        Assert.Equal(new CustomerSummary(4, "Đỗ Minh Khang", "0934781256", "Gold"), summaries[4]);
        Assert.Equal(new CustomerSummary(6, "Hoàng Đức Long", "0912873364", "Silver"), summaries[6]);
    }
}
