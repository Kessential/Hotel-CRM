namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// One state change of a ticket. FromState and ToState are the values of tickets.State:
/// Open, InProgress, Resolved, Closed. GoodwillPoints depends on the ticket type (complaint 50, others 10).
/// </summary>
public sealed record TicketStateChange(
    int TicketId,
    int CustomerId,
    string Title,
    string FromState,
    string ToState,
    DateTime ChangedAt,
    int GoodwillPoints)
{
    /// <summary>Q12: the change that closes the ticket; the two TV2 observers act only on this one.</summary>
    public bool IsClosing => ToState == "Closed";
}
