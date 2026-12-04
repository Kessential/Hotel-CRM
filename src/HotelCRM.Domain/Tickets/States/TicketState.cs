using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;

namespace HotelCRM.Domain.Tickets.States;

/// <summary>
/// State of a ticket (State pattern, Q1). <see cref="SupportTicket"/> forwards Start, Resolve, Close and
/// Reopen to its current state. This base class refuses every action; each concrete state overrides only
/// the actions that are legal in that state and moves the ticket on with <see cref="SupportTicket.MoveTo"/>.
/// <see cref="ClosedState"/> overrides nothing, so Closed is final without a line of code.
/// </summary>
public abstract class TicketState
{
    /// <summary>
    /// The four states by stored name. A lookup table instead of a <c>switch</c>: the set of states is
    /// fixed by Q1 (and by the CHECK on <c>tickets.State</c>), so the table lives here and not in Program.cs.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, TicketState> _byName =
        new TicketState[] { new OpenState(), new InProgressState(), new ResolvedState(), new ClosedState() }
            .ToDictionary(state => state.Name);

    /// <summary>Value of the <c>tickets.State</c> column: <c>Open</c>, <c>InProgress</c>, <c>Resolved</c> or <c>Closed</c>.</summary>
    public abstract string Name { get; }

    /// <summary>Name shown to users and used in messages: Mới, Đang xử lý, Đã giải quyết, Đã đóng.</summary>
    public abstract string DisplayName { get; }

    /// <summary>
    /// Whether the ticket is still being worked on: true for Open and InProgress. Active tickets count
    /// towards the agent's limit (Q2), can be assigned, and are judged late against the current time (Q3).
    /// </summary>
    public abstract bool IsActive { get; }

    /// <summary>Whether the ticket is finished for good: true for Closed only.</summary>
    public abstract bool IsClosed { get; }

    /// <summary>Returns the state object for a stored name.</summary>
    /// <param name="name">Value of <c>tickets.State</c> or <c>ticket_logs.FromState/ToState</c>.</param>
    /// <exception cref="ArgumentException">
    /// The name is not one of the four states. Not a business error: the CHECK on the column prevents it,
    /// so reaching this means corrupt data or a programming error.
    /// </exception>
    public static TicketState FromName(string name)
    {
        if (_byName.TryGetValue(name, out TicketState? state))
        {
            return state;
        }

        throw new ArgumentException($"Unknown ticket state '{name}'.", nameof(name));
    }

    /// <summary>Returns <see cref="Name"/>.</summary>
    public override string ToString()
    {
        return Name;
    }

    /// <summary>
    /// Q1: the refusal of an action that the current state does not allow, for example
    /// "Phiếu yêu cầu 12 đang ở trạng thái Đã đóng, không thể mở lại.". Also used by <see cref="SupportTicket.AssignTo"/>.
    /// </summary>
    /// <param name="ticket">Ticket the action was asked on.</param>
    /// <param name="action">The action in Vietnamese, as it reads after "không thể".</param>
    internal BusinessRuleException Refusal(SupportTicket ticket, string action)
    {
        return new BusinessRuleException(
            $"Phiếu yêu cầu {ticket.Id} đang ở trạng thái {DisplayName}, không thể {action}.");
    }

    /// <summary>Default: starting is refused.</summary>
    /// <exception cref="BusinessRuleException">Always, unless overridden.</exception>
    internal virtual void Start(SupportTicket ticket, DateTime now)
    {
        throw Refusal(ticket, "bắt đầu xử lý");
    }

    /// <summary>Default: resolving is refused.</summary>
    /// <exception cref="BusinessRuleException">Always, unless overridden.</exception>
    internal virtual void Resolve(SupportTicket ticket, string note, DateTime now)
    {
        throw Refusal(ticket, "giải quyết");
    }

    /// <summary>Default: closing is refused.</summary>
    /// <exception cref="BusinessRuleException">Always, unless overridden.</exception>
    internal virtual void Close(SupportTicket ticket, DateTime now)
    {
        throw Refusal(ticket, "đóng");
    }

    /// <summary>Default: reopening is refused.</summary>
    /// <exception cref="BusinessRuleException">Always, unless overridden.</exception>
    internal virtual void Reopen(SupportTicket ticket, DateTime now, int reopenDays, Agent agent, int activeCount, int maxActive)
    {
        throw Refusal(ticket, "mở lại");
    }
}
