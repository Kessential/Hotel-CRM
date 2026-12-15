using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Paging;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="CustomerRepository.SearchPage"/> (grid of frm201) on the seeded temporary database (P3, TV2);
/// not one of the four integration cases of PLAN 5.8. Counts are read by hand from the 30 customers of the [TV2]
/// block of seed.sql.
/// </summary>
public class CustomerSearchPageTests
{
    [Theory]
    [InlineData("do minh khang")]
    [InlineData("ĐỖ MINH KHANG")]
    [InlineData("Đỗ Minh Khang")]
    public void SearchPage_NameTypedWithOrWithoutAccents_FindsTheCustomer(string keyword)
    {
        // Arrange: customer 4 of seed.sql is "Đỗ Minh Khang".
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        PagedResult<CustomerRow> result =
            new CustomerRepository(unitOfWork).SearchPage(new CustomerFilter(keyword), new PageRequest(1));

        // Assert
        Assert.Equal(4, Assert.Single(result.Items).Id);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public void SearchPage_EmptyFilter_FirstPageOfTenInIdOrderAndTotalOfAll()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        PagedResult<CustomerRow> result = repository.SearchPage(new CustomerFilter(), new PageRequest(1));

        // Assert
        Assert.Equal(30, result.TotalCount);
        Assert.Equal(3, result.PageCount);
        Assert.Equal(Enumerable.Range(1, 10), result.Items.Select(row => row.Id));
        CustomerRow first = result.Items[0];
        Assert.Equal("Trần Quốc Bảo", first.FullName);
        Assert.Equal("0903412785", first.Phone);
        Assert.Equal("VIP", first.TierName);
        Assert.True(first.MarketingConsent);
    }

    [Fact]
    public void SearchPage_KeywordTierAndConsentTogether_EveryConditionMustHold()
    {
        // Arrange: 14 Standard customers, all with a gmail address; 7, 26, 28 and 30 refused offers.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);
        var filter = new CustomerFilter(Keyword: "gmail", TierName: "Standard", ConsentOnly: true);

        // Act
        PagedResult<CustomerRow> result = repository.SearchPage(filter, new PageRequest(1, 20));

        // Assert
        Assert.Equal(10, result.TotalCount);
        Assert.Equal([9, 12, 20, 21, 22, 23, 24, 25, 27, 29], result.Items.Select(row => row.Id));
    }

    [Fact]
    public void SearchPage_NationalityFilter_CountsOnlyThatNationality()
    {
        // Arrange: 4 foreign customers (2 Hàn Quốc, 8 Nhật Bản, 16 Pháp, 24 Mỹ).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        PagedResult<CustomerRow> result = repository.SearchPage(
            new CustomerFilter(Nationality: " Việt Nam "), new PageRequest(1));

        // Assert
        Assert.Equal(26, result.TotalCount);
    }

    [Fact]
    public void SearchPage_KeywordIsPassportNumber_FindsByIdentityNumber()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        PagedResult<CustomerRow> result = repository.SearchPage(
            new CustomerFilter(Keyword: "m48213765"), new PageRequest(1));

        // Assert
        CustomerRow row = Assert.Single(result.Items);
        Assert.Equal(2, row.Id);
    }

    [Fact]
    public void SearchPage_SortByTierDescending_FollowsTierRankNotAlphabet()
    {
        // Arrange: by name, descending would put VIP, then Standard. By rank it is VIP 1-3, then Gold 4, 5.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        PagedResult<CustomerRow> result = repository.SearchPage(
            new CustomerFilter(), new PageRequest(1, 5, nameof(CustomerRow.TierName), descending: true));

        // Assert
        Assert.Equal([1, 2, 3, 4, 5], result.Items.Select(row => row.Id));
    }

    [Fact]
    public void SearchPage_SortKeyNotInAllowList_SortsById()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        PagedResult<CustomerRow> result = repository.SearchPage(
            new CustomerFilter(), new PageRequest(1, 3, "Phone; DROP TABLE customers"));

        // Assert
        Assert.Equal([1, 2, 3], result.Items.Select(row => row.Id));
        Assert.Equal(30, result.TotalCount);
    }

    [Fact]
    public void SearchPage_PagePastTheEnd_NoRowsButTotalStillCounted()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new CustomerRepository(unitOfWork);

        // Act
        PagedResult<CustomerRow> result = repository.SearchPage(new CustomerFilter(), new PageRequest(4));

        // Assert
        Assert.Empty(result.Items);
        Assert.Equal(30, result.TotalCount);
    }
}
