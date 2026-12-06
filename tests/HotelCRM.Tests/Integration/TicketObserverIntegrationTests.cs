using HotelCRM.BLL.Observers;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// A short check of the two observers with the real repositories on the seeded temporary database (P3, TV2); not
/// one of the four integration cases of PLAN 5.8, and the whole flow L2 is tested by TV1. Hand count from seed.sql:
/// customer 12 (Standard) has 400 + 500 = 900 points; ticket 2 of that customer is a closed service request,
/// which gives 10 goodwill points, and has no goodwill line yet.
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
            2, 12, "Mượn bàn ủi", "Resolved", "Closed", new DateTime(2026, 12, 5, 9, 0, 0), 10);

        // Act
        unitOfWork.Execute(() =>
        {
            foreach (ITicketObserver observer in observers)
            {
                observer.OnStateChanged(change);
            }
        });

        // Assert
        Assert.Equal(910, points.GetBalance(12));
        Assert.Equal(2, points.GetLedger(12)[0].TicketId);
        Assert.Equal(910, customers.FindById(12)!.LifetimePoints);
        Interaction latest = interactions.GetByCustomer(12)[0];
        Assert.Equal(2, latest.TicketId);
        Assert.Equal(ContactChannel.System, latest.Channel);
    }
}
