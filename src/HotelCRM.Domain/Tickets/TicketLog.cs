using HotelCRM.Domain.Common;
using HotelCRM.Domain.Tickets.States;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// One line of the handling log of a ticket (BM2, table <c>ticket_logs</c>). The ticket service writes exactly
/// one line for every successful action, in the same transaction as the change of the ticket (Q1).
/// <see cref="EmployeeId"/> is the employee who acted, not the assigned agent.
/// </summary>
public sealed class TicketLog
{
    /// <summary>Creates a log line.</summary>
    /// <param name="ticketId">Ticket the action was done on.</param>
    /// <param name="employeeId">Employee who did it (the actor).</param>
    /// <param name="action">What was done.</param>
    /// <param name="fromState">State before the action; null only for <see cref="TicketAction.Create"/>.</param>
    /// <param name="toState">State after the action (the same as before for <see cref="TicketAction.Assign"/>).</param>
    /// <param name="note">Free note, trimmed; required for <see cref="TicketAction.Resolve"/>.</param>
    /// <param name="at">Time of the action.</param>
    /// <exception cref="ValidationException">A resolve line has no note.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="fromState"/> is null for an action other than Create, or given for Create: a programming
    /// error of the caller, not something the user can fix.
    /// </exception>
    public TicketLog(
        int ticketId,
        int employeeId,
        TicketAction action,
        TicketState? fromState,
        TicketState toState,
        string note,
        DateTime at)
    {
        string trimmedNote = note?.Trim() ?? string.Empty;
        if (action == TicketAction.Resolve && trimmedNote.Length == 0)
        {
            throw new ValidationException("Cần nhập ghi chú cách giải quyết.");
        }

        if ((action == TicketAction.Create) != (fromState is null))
        {
            throw new ArgumentException("Only the Create line has no state before.", nameof(fromState));
        }

        TicketId = ticketId;
        EmployeeId = employeeId;
        Action = action;
        FromState = fromState;
        ToState = toState;
        Note = trimmedNote;
        At = at;
    }

    /// <summary>Ticket the action was done on.</summary>
    public int TicketId { get; }

    /// <summary>Employee who did it.</summary>
    public int EmployeeId { get; }

    /// <summary>What was done.</summary>
    public TicketAction Action { get; }

    /// <summary>State before the action; null for the Create line.</summary>
    public TicketState? FromState { get; }

    /// <summary>State after the action.</summary>
    public TicketState ToState { get; }

    /// <summary>Note; empty when none was written.</summary>
    public string Note { get; }

    /// <summary>Time of the action.</summary>
    public DateTime At { get; }
}
