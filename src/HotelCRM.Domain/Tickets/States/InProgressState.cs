using HotelCRM.Domain.Common;

namespace HotelCRM.Domain.Tickets.States;

/// <summary>A ticket the assigned agent is working on ("Đang xử lý"). Only Resolve is allowed.</summary>
public sealed class InProgressState : TicketState
{
    /// <summary>Value of <see cref="Name"/> for this state.</summary>
    public const string StateName = "InProgress";

    /// <inheritdoc />
    public override string Name => StateName;

    /// <inheritdoc />
    public override string DisplayName => "Đang xử lý";

    /// <summary>True.</summary>
    public override bool IsActive => true;

    /// <summary>False.</summary>
    public override bool IsClosed => false;

    /// <summary>
    /// Q1: stores the trimmed note and the time with <see cref="SupportTicket.RecordResolution"/> and moves
    /// the ticket to <see cref="ResolvedState"/>. The note is checked before anything changes.
    /// </summary>
    /// <exception cref="ValidationException">The note is null, empty or only spaces.</exception>
    internal override void Resolve(SupportTicket ticket, string note, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            throw new ValidationException("Cần nhập ghi chú cách giải quyết.");
        }

        ticket.RecordResolution(note.Trim(), now);
        ticket.MoveTo(new ResolvedState(), now);
    }
}
