namespace HotelCRM.Domain.Tickets;

/// <summary>
/// Why a ticket is in the "Việc cần làm" block of frm001 (<c>09-giao-dien.md</c> 2.2). The order of the values
/// is the order the groups are listed in.
/// </summary>
public enum TodoReason
{
    /// <summary>The employee holds the ticket and has not finished it.</summary>
    Assigned,

    /// <summary>A new ticket nobody is assigned to.</summary>
    Unassigned,

    /// <summary>A ticket still being handled whose deadline has passed.</summary>
    Overdue,

    /// <summary>A resolved ticket waiting to be closed.</summary>
    AwaitingClosure,
}
