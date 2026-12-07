using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Checks <see cref="InteractionRepository"/> on the seeded temporary database (P3, TV2); not one of the four
/// integration cases of PLAN 5.8. Expected rows are read by hand from the interactions of seed.sql.
/// </summary>
public class InteractionRepositoryTests
{
    [Fact]
    public void GetByCustomer_CustomerTwelve_FiveRowsNewestFirst()
    {
        // Arrange: customer 12 has rows 71 (10/09), 21 (14/09), 51 (02/11), 90 (06/11) and 55 (08/11).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new InteractionRepository(unitOfWork);

        // Act
        IReadOnlyList<Interaction> interactions = repository.GetByCustomer(12);

        // Assert
        Assert.Equal([55, 90, 51, 21, 71], interactions.Select(interaction => interaction.Id));
        Interaction latest = interactions[0];
        Assert.Equal(ContactChannel.FrontDesk, latest.Channel);
        Assert.Equal("Trả phòng 303, +500 điểm.", latest.Summary);
        Assert.Equal(new DateTime(2026, 11, 8, 11, 15, 0), latest.OccurredAt);
        Assert.Equal(3, latest.EmployeeId);
        Assert.Null(latest.TicketId);
    }

    [Fact]
    public void GetByCustomer_UnknownCustomer_ReturnsEmptyList()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new InteractionRepository(unitOfWork);

        // Act
        IReadOnlyList<Interaction> interactions = repository.GetByCustomer(999);

        // Assert
        Assert.Empty(interactions);
    }

    [Theory]
    [InlineData(12, true)]
    [InlineData(999, false)]
    public void HasAnyForCustomer_SeededAndUnknownCustomer_TellsWhetherARowExists(int customerId, bool expected)
    {
        // Arrange: customer 12 has five rows in the seed; nobody has Id 999.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new InteractionRepository(unitOfWork);

        // Act
        bool exists = repository.HasAnyForCustomer(customerId);

        // Assert
        Assert.Equal(expected, exists);
    }

    [Fact]
    public void Add_SystemRowWithoutEmployee_GetsNextIdAndComesFirstForTheCustomer()
    {
        // Arrange: the seed has interactions 1-97; customer 30 has one row, on 20/11.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new InteractionRepository(unitOfWork);
        var interaction = new Interaction(
            0, 30, ContactChannel.System, "Ghi tự động khi đóng phiếu.", new DateTime(2026, 12, 4, 9, 0, 0), null, null);

        // Act
        int id = repository.Add(interaction);
        IReadOnlyList<Interaction> saved = repository.GetByCustomer(30);

        // Assert
        Assert.Equal(98, id);
        Assert.Equal(2, saved.Count);
        Assert.Equal(98, saved[0].Id);
        Assert.Equal(ContactChannel.System, saved[0].Channel);
        Assert.Null(saved[0].EmployeeId);
    }

    [Fact]
    public void Add_UnknownCustomer_ForeignKeyStopsItAsDataAccessException()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new InteractionRepository(unitOfWork);
        var interaction = new Interaction(
            0, 999, ContactChannel.Phone, "Khách gọi hỏi giá phòng.", new DateTime(2026, 12, 4, 9, 0, 0), 3, null);

        // Act
        var exception = Assert.Throws<DataAccessException>(() => repository.Add(interaction));

        // Assert
        Assert.Equal("Không lưu được tương tác với khách hàng.", exception.Message);
    }
}
