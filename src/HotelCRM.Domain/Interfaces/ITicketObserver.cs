namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// Receives every state change of a ticket (Observer). Called inside the caller's IUnitOfWork.Execute of TicketService;
/// an exception thrown here rolls back the whole operation, the ticket change included (L2, Q12).
/// </summary>
public interface ITicketObserver
{
    void OnStateChanged(TicketStateChange change);
}
