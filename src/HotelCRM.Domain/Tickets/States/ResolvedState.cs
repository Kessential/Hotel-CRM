using System.Globalization;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;

namespace HotelCRM.Domain.Tickets.States;

/// <summary>A ticket the agent has finished ("Đã giải quyết"). It can be closed, or reopened within the reopen window.</summary>
public sealed class ResolvedState : TicketState
{
    /// <summary>Value of <see cref="Name"/> for this state.</summary>
    public const string StateName = "Resolved";

    /// <inheritdoc />
    public override string Name => StateName;

    /// <inheritdoc />
    public override string DisplayName => "Đã giải quyết";

    /// <summary>False.</summary>
    public override bool IsActive => false;

    /// <summary>False.</summary>
    public override bool IsClosed => false;

    /// <summary>Q1 (L2): records the closing time and moves the ticket to <see cref="ClosedState"/>.</summary>
    internal override void Close(SupportTicket ticket, DateTime now)
    {
        ticket.RecordClosure(now);
        ticket.MoveTo(new ClosedState(), now);
    }

    /// <summary>
    /// Q1, Q2: moves the ticket back to <see cref="InProgressState"/>, assigned to <paramref name="agent"/>.
    /// Checks in this order before changing anything: <c>now ≤ ResolvedAt + reopenDays</c>, then
    /// <see cref="Agent.EnsureCanTake"/> (a reopened ticket counts again towards the agent's limit).
    /// The old resolution note and time are kept.
    /// </summary>
    /// <exception cref="BusinessRuleException">The reopen window has passed, or the agent already holds <paramref name="maxActive"/> tickets.</exception>
    internal override void Reopen(SupportTicket ticket, DateTime now, int reopenDays, Agent agent, int activeCount, int maxActive)
    {
        // A Resolved ticket always has ResolvedAt (CHECK on tickets.ResolvedAt).
        DateTime deadline = ticket.ResolvedAt!.Value.AddDays(reopenDays);
        if (now > deadline)
        {
            throw new BusinessRuleException(string.Format(
                CultureInfo.InvariantCulture,
                "Phiếu yêu cầu {0} chỉ mở lại được trong {1} ngày sau khi giải quyết (đến {2:dd/MM/yyyy HH:mm}).",
                ticket.Id,
                reopenDays,
                deadline));
        }

        agent.EnsureCanTake(activeCount, maxActive);

        ticket.RecordAssignment(agent.Id);
        ticket.MoveTo(new InProgressState(), now);
    }
}
