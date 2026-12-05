namespace HotelCRM.Domain.Tickets;

/// <summary>
/// The filter bar of frm103 (<c>09-giao-dien.md</c> 3.5). Every value is optional and the ones given must all
/// match. The page checks that <see cref="To"/> is not before <see cref="From"/>.
/// </summary>
/// <param name="StateName">Stored state name (<c>TicketState.Name</c>), or null for every state.</param>
/// <param name="ActiveOnly">Only Open and InProgress tickets: the list frm104 opens when it has no ticket number.</param>
/// <param name="Priority">Stored priority, the one after the tier boost of Q3.</param>
/// <param name="TypeKey">Value of <c>tickets.Type</c>.</param>
/// <param name="AgentId">Only tickets assigned to this employee.</param>
/// <param name="UnassignedOnly">Only tickets nobody is assigned to ("Chưa giao").</param>
/// <param name="From">First creation date, the whole day included.</param>
/// <param name="To">Last creation date, the whole day included.</param>
/// <param name="Keyword">Ticket number, part of the title, or part of the customer's name, phone or email.</param>
/// <param name="OverdueOnly">Only tickets that missed their deadline (Q3, <see cref="SupportTicket.IsOverdue"/>).</param>
public sealed record TicketFilter(
    string? StateName = null,
    bool ActiveOnly = false,
    TicketPriority? Priority = null,
    string? TypeKey = null,
    int? AgentId = null,
    bool UnassignedOnly = false,
    DateTime? From = null,
    DateTime? To = null,
    string? Keyword = null,
    bool OverdueOnly = false);
