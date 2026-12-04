using HotelCRM.Domain.Tickets.States;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// One line of the handling log as frm104 shows it (BM2): a <see cref="TicketLog"/> with the name of the
/// employee who acted. Declared here, not in the DAL, because the service returns it and the BLL only sees
/// the Domain.
/// </summary>
/// <param name="At">Time of the action.</param>
/// <param name="EmployeeName">Full name of the employee who acted.</param>
/// <param name="Action">What was done.</param>
/// <param name="FromState">State before the action; null for the Create line.</param>
/// <param name="ToState">State after the action.</param>
/// <param name="Note">Note; empty when none was written.</param>
public sealed record TicketLogRow(
    DateTime At,
    string EmployeeName,
    TicketAction Action,
    TicketState? FromState,
    TicketState ToState,
    string Note);
