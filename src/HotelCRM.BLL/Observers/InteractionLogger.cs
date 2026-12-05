using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.BLL.Observers;

/// <summary>
/// Q12, flow L2: records the closing of a ticket in the contact history of its customer. A second
/// ConcreteObserver of <see cref="ITicketObserver"/>, independent of <see cref="GoodwillPointsObserver"/>; it runs
/// inside the transaction of the closing.
/// </summary>
public sealed class InteractionLogger : ITicketObserver
{
    private readonly IInteractionRepository _interactions;

    /// <summary>Creates the observer on the request's repository.</summary>
    public InteractionLogger(IInteractionRepository interactions)
    {
        _interactions = interactions;
    }

    /// <summary>
    /// When the ticket is being closed, writes one System interaction linked to the ticket; a System row carries
    /// no employee. Any other state change is ignored.
    /// </summary>
    /// <exception cref="DataAccessException">The database could not be written.</exception>
    public void OnStateChanged(TicketStateChange change)
    {
        if (!change.IsClosing)
        {
            return;
        }

        _interactions.Add(new Interaction(
            0, change.CustomerId, ContactChannel.System, $"Đã đóng phiếu yêu cầu {change.TicketId}: {change.Title}",
            change.ChangedAt, employeeId: null, change.TicketId));
    }
}
