using HotelCRM.Domain.Common;

namespace HotelCRM.Domain.Tickets.States;

/// <summary>A new ticket ("Mới") waiting to be assigned and started. Only Start is allowed.</summary>
public sealed class OpenState : TicketState
{
    /// <summary>Value of <see cref="Name"/> for this state.</summary>
    public const string StateName = "Open";

    /// <inheritdoc />
    public override string Name => StateName;

    /// <inheritdoc />
    public override string DisplayName => "Mới";

    /// <summary>True.</summary>
    public override bool IsActive => true;

    /// <summary>False.</summary>
    public override bool IsClosed => false;

    /// <summary>Q1: moves the ticket to <see cref="InProgressState"/> once an agent is assigned.</summary>
    /// <exception cref="BusinessRuleException">No agent is assigned to the ticket.</exception>
    internal override void Start(SupportTicket ticket, DateTime now)
    {
        if (ticket.AssignedAgentId is null)
        {
            throw new BusinessRuleException(
                $"Phiếu yêu cầu {ticket.Id} chưa được phân công, không thể bắt đầu xử lý.");
        }

        ticket.MoveTo(new InProgressState(), now);
    }
}
