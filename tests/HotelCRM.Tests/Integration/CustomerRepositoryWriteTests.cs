using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks the writes of <see cref="CustomerRepository"/> and its Q7 lookup on the seeded temporary database
/// (P3, TV2); not one of the four integration cases of PLAN 5.8.
/// </summary>
public class CustomerRepositoryWriteTests
{
    private static readonly DateTime Now = new(2026, 12, 4, 9, 30, 0);

    [Fact]
    public void Add_NewCustomer_GetsNextIdAndReadsBackAsStandardWithNoPoints()
    {
        // Arrange: the seed has customers 1-30.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);
        Customer customer = NewCustomer("0911222333", "minh.le@gmail.com", "001095001234");

        // Act
        int id = repository.Add(customer);
        Customer? saved = repository.FindById(id);

        // Assert
        Assert.Equal(31, id);
        Assert.NotNull(saved);
        Assert.Equal("Lê Văn Minh", saved.FullName);
        Assert.Equal(new DateTime(1995, 6, 1), saved.DateOfBirth);
        Assert.Equal("Standard", saved.Tier.Name);
        Assert.Equal(0, saved.LifetimePoints);
        Assert.Equal(Now, saved.CreatedAt);
        Assert.Equal("Thích phòng gần thang máy.", saved.Notes);
    }

    [Fact]
    public void Update_ProfileChangedAndTierRaised_WritesTierButLifetimePointsStillComeFromLedger()
    {
        // Arrange: customer 12 is Standard with 900 points; +4,200 passes Silver (1,000) and Gold (5,000).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);
        Customer customer = repository.FindById(12)!;
        customer.UpdateProfile(
            customer.FullName, customer.Phone, "an.nv@outlook.com", customer.IdentityNumber, customer.Nationality,
            null, false, "Đổi email công việc.", Now);
        customer.EarnPoints(4200);

        // Act
        repository.Update(customer);
        Customer saved = repository.FindById(12)!;

        // Assert: no ledger line was added here, so the lifetime points read back are still the 900 of the seed.
        Assert.Equal("an.nv@outlook.com", saved.Email);
        Assert.Null(saved.DateOfBirth);
        Assert.False(saved.MarketingConsent);
        Assert.Equal("Đổi email công việc.", saved.Notes);
        Assert.Equal("Gold", saved.Tier.Name);
        Assert.Equal(900, saved.LifetimePoints);
        Assert.Equal(new DateTime(2026, 8, 31, 8, 12, 0), saved.CreatedAt);
    }

    [Fact]
    public void FindDuplicates_PhoneAndEmailOfCustomerOneInOtherCase_FlagsThoseTwoOnly()
    {
        // Arrange: customer 1 has 0903412785 and bao.tranquoc@gmail.com.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);
        Customer customer = NewCustomer("0903412785", "Bao.TranQuoc@Gmail.com", "001095001234");

        // Act
        CustomerDuplicates duplicates = repository.FindDuplicates(customer);

        // Assert
        Assert.Equal(new CustomerDuplicates(PhoneTaken: true, EmailTaken: true, IdentityTaken: false), duplicates);
    }

    [Fact]
    public void FindDuplicates_SavedCustomerUnchanged_DoesNotClashWithItself()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);
        Customer customer = repository.FindById(1)!;

        // Act
        CustomerDuplicates duplicates = repository.FindDuplicates(customer);

        // Assert
        Assert.Equal(new CustomerDuplicates(false, false, false), duplicates);
    }

    [Fact]
    public void FindDuplicates_IdentityNumberOfCustomerTwo_FlagsIdentity()
    {
        // Arrange: customer 2 has passport M48213765.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);
        Customer customer = new(
            0, "Park Ji-woo", "0911222333", "jiwoo.park@naver.com", "m48213765", "Hàn Quốc", null, true, "", Now);

        // Act
        CustomerDuplicates duplicates = repository.FindDuplicates(customer);

        // Assert
        Assert.Equal(new CustomerDuplicates(false, false, IdentityTaken: true), duplicates);
    }

    [Fact]
    public void Delete_CustomerWithNothingPointingToIt_RemovesTheRow()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);
        int id = repository.Add(NewCustomer("0911222333", "minh.le@gmail.com", "001095001234"));

        // Act
        repository.Delete(id);

        // Assert
        Assert.Null(repository.FindById(id));
    }

    [Fact]
    public void Delete_CustomerWithBookings_ForeignKeyStopsItAsDataAccessException()
    {
        // Arrange: customer 1 has bookings, ledger lines and interactions (RESTRICT, the second barrier of Q13).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        var exception = Assert.Throws<DataAccessException>(() => repository.Delete(1));

        // Assert
        Assert.Equal("Không xóa được khách hàng 1.", exception.Message);
        Assert.NotNull(repository.FindById(1));
    }

    [Fact]
    public void Add_PhoneAlreadyUsed_UniqueColumnStopsItAsDataAccessException()
    {
        // Arrange: the service checks Q7 first; the UNIQUE column is the second barrier.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        var exception = Assert.Throws<DataAccessException>(
            () => repository.Add(NewCustomer("0903412785", "minh.le@gmail.com", "001095001234")));

        // Assert
        Assert.Equal("Không lưu được khách hàng mới.", exception.Message);
    }

    private static Customer NewCustomer(string phone, string email, string identityNumber)
    {
        return new Customer(
            0, "Lê Văn Minh", phone, email, identityNumber, "Việt Nam", new DateTime(1995, 6, 1), true,
            "Thích phòng gần thang máy.", Now);
    }
}
