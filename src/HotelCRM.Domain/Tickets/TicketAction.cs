namespace HotelCRM.Domain.Tickets;

/// <summary>
/// What an employee did to a ticket; value of <c>ticket_logs.Action</c> (BM2 "Việc đã làm").
/// Shown as Lập, Phân công, Bắt đầu, Giải quyết, Đóng, Mở lại.
/// </summary>
public enum TicketAction
{
    /// <summary>The ticket was filed (no state before).</summary>
    Create,

    /// <summary>The ticket was assigned or reassigned; the state does not change.</summary>
    Assign,

    /// <summary>Open to InProgress.</summary>
    Start,

    /// <summary>InProgress to Resolved; the note is required.</summary>
    Resolve,

    /// <summary>Resolved to Closed.</summary>
    Close,

    /// <summary>Resolved back to InProgress.</summary>
    Reopen,
}
