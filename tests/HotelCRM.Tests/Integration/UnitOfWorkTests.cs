using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Tickets;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// The two rules of <see cref="UnitOfWork.Execute{T}"/> that L2 and L3 rely on (question 7.13 of the P2 task
/// file; not one of the four integration cases of PLAN 5.8): a nested call joins the outer transaction, and an
/// exception rolls back the work of every level. The writes are tickets, whose <c>Add</c> runs its own nested
/// <c>Execute</c> for the ticket and its Create log line.
/// </summary>
public class UnitOfWorkTests
{
    private const string CountTickets = "SELECT COUNT(*) FROM tickets;";
    private const string CountLogs = "SELECT COUNT(*) FROM ticket_logs;";

    [Fact]
    public void Execute_NestedCall_JoinsOuterTransaction()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        CustomerCareTestRows.InsertCustomerStays(database);
        long seenByOthersInside = -1;
        using (UnitOfWork unitOfWork = database.CreateUnitOfWork())
        {
            TicketRepository repository = CustomerCareTestRows.NewTicketRepository(unitOfWork);

            // Act
            unitOfWork.Execute(() =>
            {
                unitOfWork.Execute(() => repository.Add(NewServiceRequest()));
                // Had the nested call committed on its own, another connection would already see the ticket.
                seenByOthersInside = CustomerCareTestRows.Scalar(database, CountTickets);
            });
        }

        // Assert
        Assert.Equal(0, seenByOthersInside);
        Assert.Equal(1, CustomerCareTestRows.Scalar(database, CountTickets));
        Assert.Equal(1, CustomerCareTestRows.Scalar(database, CountLogs));
    }

    [Fact]
    public void Execute_ExceptionAfterNestedCall_RollsBackBothLevels()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        CustomerCareTestRows.InsertCustomerStays(database);
        var failure = new InvalidOperationException("Lỗi giả sau khi lớp trong đã ghi.");
        Exception? thrown;
        using (UnitOfWork unitOfWork = database.CreateUnitOfWork())
        {
            TicketRepository repository = CustomerCareTestRows.NewTicketRepository(unitOfWork);

            // Act
            thrown = Record.Exception(() => unitOfWork.Execute(() =>
            {
                unitOfWork.Execute(() => repository.Add(NewServiceRequest()));
                repository.Add(NewServiceRequest());
                throw failure;
            }));
        }

        // Assert: the same exception comes out, and neither level left a ticket or a log line.
        Assert.Same(failure, thrown);
        Assert.Equal(0, CustomerCareTestRows.Scalar(database, CountTickets));
        Assert.Equal(0, CustomerCareTestRows.Scalar(database, CountLogs));
    }

    private static SupportTicket NewServiceRequest()
    {
        return TicketTestData.Factories()[ServiceRequestTicket.TypeKey].Create(
            CustomerCareTestRows.CustomerId,
            "Thêm khăn tắm",
            string.Empty,
            TicketPriority.Medium,
            TicketTestData.Standard,
            TicketTestData.ManagerId,
            TicketTestData.Now,
            roomId: null);
    }
}
