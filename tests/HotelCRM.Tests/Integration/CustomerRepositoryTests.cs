using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="CustomerRepository"/> on the seeded temporary database (P3, TV2); not one of the four
/// integration cases of PLAN 5.8. Expected values are read by hand from the [TV2] block of seed.sql.
/// </summary>
public class CustomerRepositoryTests
{
    [Fact]
    public void FindById_CustomerWhoRedeemedRewards_LifetimePointsLeaveRedemptionsOut()
    {
        // Arrange: customer 1 earned 15,500 points from stays and 20 goodwill points, and spent 4,500 on rewards.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        Customer? customer = repository.FindById(1);

        // Assert
        Assert.NotNull(customer);
        Assert.Equal("Trần Quốc Bảo", customer.FullName);
        Assert.Equal("VIP", customer.Tier.Name);
        Assert.Equal(15520, customer.LifetimePoints);
        Assert.Equal(new DateTime(1985, 2, 14), customer.DateOfBirth);
        Assert.Equal(new DateTime(2026, 3, 2, 9, 10, 0), customer.CreatedAt);
        Assert.True(customer.MarketingConsent);
    }

    [Fact]
    public void FindById_ForeignCustomerWithoutBirthDate_RestoresPassportAndNullDate()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        Customer? customer = repository.FindById(24);

        // Assert
        Assert.NotNull(customer);
        Assert.Equal("Mỹ", customer.Nationality);
        Assert.Equal("567812349", customer.IdentityNumber);
        Assert.Null(customer.DateOfBirth);
        Assert.Equal("Standard", customer.Tier.Name);
        Assert.Equal(425, customer.LifetimePoints);
    }

    [Fact]
    public void FindById_UnknownId_ReturnsNull()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        Customer? customer = repository.FindById(31);

        // Assert
        Assert.Null(customer);
    }

    [Fact]
    public void FindByIds_UnsortedRepeatedAndUnknownIds_ReturnsExistingOnceInIdOrder()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        IReadOnlyList<Customer> customers = repository.FindByIds([5, 2, 99, 2]);

        // Assert
        Assert.Equal([2, 5], customers.Select(customer => customer.Id));
        Assert.Equal([15150, 5260], customers.Select(customer => customer.LifetimePoints));
    }

    [Fact]
    public void FindByIds_EveryCustomer_AllSeedRowsPassTheDomainChecks()
    {
        // Arrange: Person checks name, phone and email again when a customer is restored.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        IReadOnlyList<Customer> customers = repository.FindByIds(Enumerable.Range(1, 30).ToList());

        // Assert
        Assert.Equal(30, customers.Count);
    }

    [Fact]
    public void Search_LowerCaseSurname_ReturnsMatchesOrderedByName()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        IReadOnlyList<Customer> customers = repository.Search("nguyễn", 20);

        // Assert
        Assert.Equal(["Nguyễn Hữu Nghĩa", "Nguyễn Văn An"], customers.Select(customer => customer.FullName));
    }

    [Fact]
    public void Search_KeywordMatchingManyEmails_StopsAtTheLimit()
    {
        // Arrange: 25 customers have a gmail.com address.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        IReadOnlyList<Customer> customers = repository.Search("GMAIL", 3);

        // Assert
        Assert.Equal([10, 18, 27], customers.Select(customer => customer.Id));
    }

    [Fact]
    public void Search_PercentSign_IsSearchedAsAPlainCharacter()
    {
        // Arrange: no name, phone or email contains "%"; as a wildcard it would match every customer.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        IReadOnlyList<Customer> customers = repository.Search("%", 20);

        // Assert
        Assert.Empty(customers);
    }

    [Fact]
    public void FindIds_PartOfPhoneNumber_ReturnsEveryMatchingId()
    {
        // Arrange: 0912456738 (customer 12) and 0912873364 (customer 6).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        IReadOnlyList<int> ids = repository.FindIds("0912");

        // Assert
        Assert.Equal([6, 12], ids);
    }
}
