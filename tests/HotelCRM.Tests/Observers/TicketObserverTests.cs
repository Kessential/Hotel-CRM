using HotelCRM.BLL.Observers;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Tests.Customers;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Observers;

/// <summary>Q12: what the two observers of TV2 do when a ticket changes state; on fakes only.</summary>
public class TicketObserverTests
{
    private const int CustomerId = 1;

    private readonly FakeCustomerRepository _customers = new();
    private readonly FakePointTransactionRepository _points = new();
    private readonly FakeInteractionRepository _interactions = new();

    [Fact]
    public void GoodwillPoints_ClosingComplaint_AddsLedgerLineAndMovesTierUp()
    {
        // Arrange: 980 lifetime points, 20 short of Silver.
        Customer customer = CustomerTestData.NewCustomer(CustomerId);
        customer.EarnPoints(980);
        _customers.Put(customer);
        ITicketObserver observer = new GoodwillPointsObserver(_customers, _points);

        // Act
        observer.OnStateChanged(Change("Resolved", "Closed", goodwillPoints: 50));

        // Assert
        PointTransaction line = Assert.Single(_points.Added);
        Assert.Equal(50, line.Points);
        Assert.Equal(PointReason.Goodwill, line.Reason);
        Assert.Equal(12, line.TicketId);
        Assert.Equal(CustomerTestData.Now, line.CreatedAt);
        Assert.Equal(1030, customer.LifetimePoints);
        Assert.IsType<SilverTier>(customer.Tier);
        Assert.Equal([CustomerId], _customers.Updated);
    }

    [Theory]
    [InlineData("Open", "InProgress")]
    [InlineData("InProgress", "Resolved")]
    [InlineData("Resolved", "InProgress")]
    public void Observers_ChangeThatDoesNotClose_WriteNothing(string from, string to)
    {
        _customers.Put(CustomerTestData.NewCustomer(CustomerId));
        ITicketObserver[] observers =
            [new GoodwillPointsObserver(_customers, _points), new InteractionLogger(_interactions)];

        foreach (ITicketObserver observer in observers)
        {
            observer.OnStateChanged(Change(from, to, goodwillPoints: 50));
        }

        Assert.Empty(_points.Added);
        Assert.Empty(_customers.Updated);
        Assert.Empty(_interactions.Items);
    }

    [Fact]
    public void GoodwillPoints_UnknownCustomer_ThrowsBusinessRuleAndAddsNothing()
    {
        ITicketObserver observer = new GoodwillPointsObserver(_customers, _points);

        var error = Assert.Throws<BusinessRuleException>(
            () => observer.OnStateChanged(Change("Resolved", "Closed", goodwillPoints: 50)));

        Assert.Equal("Không tìm thấy khách hàng 1.", error.Message);
        Assert.Empty(_points.Added);
    }

    [Fact]
    public void InteractionLogger_ClosingTicket_WritesSystemInteractionLinkedToTicket()
    {
        ITicketObserver observer = new InteractionLogger(_interactions);

        observer.OnStateChanged(Change("Resolved", "Closed", goodwillPoints: 10));

        Interaction added = Assert.Single(_interactions.Items);
        Assert.Equal(CustomerId, added.CustomerId);
        Assert.Equal(ContactChannel.System, added.Channel);
        Assert.Null(added.EmployeeId);
        Assert.Equal(12, added.TicketId);
        Assert.Equal("Đã đóng phiếu yêu cầu 12: Phòng ồn", added.Summary);
        Assert.Equal(CustomerTestData.Now, added.OccurredAt);
    }

    private static TicketStateChange Change(string from, string to, int goodwillPoints)
    {
        return new TicketStateChange(12, CustomerId, "Phòng ồn", from, to, CustomerTestData.Now, goodwillPoints);
    }
}
