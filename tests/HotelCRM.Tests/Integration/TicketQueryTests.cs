using HotelCRM.BLL.Queries;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of <see cref="TicketQuery"/> on a temporary database (P3-M6); not one of the four integration
/// cases of PLAN 5.8. The tickets are those of <see cref="CustomerCareTestRows.InsertCustomerTickets"/>.
/// </summary>
public class TicketQueryTests
{
    [Theory]
    [InlineData(9005, true)]    // only a closed ticket: it still counts (Q13)
    [InlineData(9004, false)]   // no ticket
    public void HasAnyTicket_CustomerWithOrWithoutTickets_AnswersFromAnyState(int customerId, bool expected)
    {
        // Arrange
        using var database = NewDatabaseWithTickets();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        bool hasTicket = NewQuery(unitOfWork).HasAnyTicket(customerId);

        // Assert
        Assert.Equal(expected, hasTicket);
    }

    [Fact]
    public void GetCustomersWithOpenComplaints_MixedCustomers_ReturnsThoseAskedWithAComplaintNotClosed()
    {
        // Arrange
        using var database = NewDatabaseWithTickets();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act: 9003 has an open complaint but is not asked about.
        IReadOnlySet<int> customers = NewQuery(unitOfWork).GetCustomersWithOpenComplaints([9001, 9002, 9004, 9005]);

        // Assert: 9001's complaint is Resolved, so not closed; 9002's complaint is Closed (its open ticket is a
        // service request).
        Assert.Equal([9001], customers);
    }

    [Fact]
    public void GetCustomerTickets_TwoTickets_ReturnsNewestFirstWithDisplayNames()
    {
        // Arrange
        using var database = NewDatabaseWithTickets();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<CustomerTicket> tickets = NewQuery(unitOfWork).GetCustomerTickets(9001);

        // Assert
        Assert.Equal(
            [
                new CustomerTicket(9002, "Sửa chữa", "Hỏng vòi sen", "Đã đóng", new DateTime(2026, 11, 5, 9, 0, 0)),
                new CustomerTicket(9001, "Khiếu nại", "Phòng ồn", "Đã giải quyết", new DateTime(2026, 11, 1, 9, 0, 0)),
            ],
            tickets);
    }

    [Fact]
    public void GetCustomersWithOpenComplaints_EmptyList_ReturnsEmptyWithoutQuery()
    {
        // Arrange
        using UnitOfWork unitOfWork = CustomerCareTestRows.NewUnitOfWorkWithoutDatabase();

        // Act
        IReadOnlySet<int> customers = NewQuery(unitOfWork).GetCustomersWithOpenComplaints([]);

        // Assert
        Assert.Empty(customers);
    }

    private static TestDatabase NewDatabaseWithTickets()
    {
        var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.InsertCustomerTickets(database);
        return database;
    }

    private static TicketQuery NewQuery(UnitOfWork unitOfWork)
    {
        return new TicketQuery(CustomerCareTestRows.NewTicketRepository(unitOfWork), TicketTestData.Factories());
    }
}
