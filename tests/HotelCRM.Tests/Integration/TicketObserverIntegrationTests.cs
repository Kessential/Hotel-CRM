using HotelCRM.BLL.Observers;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// A short check of the two observers with the real repositories on the seeded temporary database (P3, TV2); not
/// one of the four integration cases of PLAN 5.8, and the whole flow L2 is tested by TV1. Hand count from seed.sql:
/// customer 5 (Gold) has 1000 + 3000 + 1200 points from stays and 50 + 10 goodwill points = 5260; ticket 30 of that
/// customer is a resolved complaint, which gives 50 goodwill points when closed, and has no goodwill line yet.
/// </summary>
public class TicketObserverIntegrationTests
{
    [Fact]
    public void Observers_ClosingSeededTicket_StorePointsAndInteraction()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var customers = new CustomerRepository(unitOfWork);
        var points = new PointTransactionRepository(unitOfWork);
        var interactions = new InteractionRepository(unitOfWork);
        ITicketObserver[] observers =
            [new GoodwillPointsObserver(customers, points), new InteractionLogger(interactions)];
        var change = new TicketStateChange(
            30, 5, "Phòng 403 cách âm kém", "Resolved", "Closed", new DateTime(2026, 12, 5, 9, 0, 0), 50);

        // Act
        unitOfWork.Execute(() =>
        {
            foreach (ITicketObserver observer in observers)
            {
                observer.OnStateChanged(change);
            }
        });

        // Assert
        Assert.Equal(5310, points.GetBalance(5));
        Assert.Equal(30, points.GetLedger(5)[0].TicketId);
        Assert.Equal(5310, customers.FindById(5)!.LifetimePoints);
        Interaction latest = interactions.GetByCustomer(5)[0];
        Assert.Equal(30, latest.TicketId);
        Assert.Equal(ContactChannel.System, latest.Channel);
    }
}
