namespace HotelCRM.BLL.Services;

/// <summary>One row of the "Phiếu đang giữ" tab of frm101 (Detail): an active ticket of the department.</summary>
/// <param name="Id">Ticket number; the row opens <c>frm104_nv_ticket_process?id=</c>.</param>
/// <param name="Title">Ticket title.</param>
/// <param name="AgentName">Full name of the employee the ticket is assigned to.</param>
/// <param name="State">Stored state name (<c>TicketState.Name</c>), for the colour of the badge.</param>
/// <param name="StateDisplayName">State as users read it: "Mới", "Đang xử lý".</param>
/// <param name="DueAt">SLA deadline.</param>
/// <param name="IsOverdue">Whether the deadline has passed at the time of the clock (Q3, <c>SupportTicket.IsOverdue</c>).</param>
public sealed record HeldTicketRow(
    int Id,
    string Title,
    string AgentName,
    string State,
    string StateDisplayName,
    DateTime DueAt,
    bool IsOverdue);
