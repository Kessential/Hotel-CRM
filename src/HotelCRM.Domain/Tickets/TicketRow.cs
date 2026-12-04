using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// One row of the ticket grid of frm103: the ticket and the names the grid shows. The SLA label is computed by
/// the page from the ticket at the time it is loaded; nothing of it is stored.
/// </summary>
/// <param name="Ticket">The ticket.</param>
/// <param name="TypeName">Kind of ticket as users read it: Khiếu nại, Yêu cầu dịch vụ, Sửa chữa.</param>
/// <param name="Customer">Name, phone and current tier of the customer.</param>
/// <param name="RoomNumber">Number of the ticket's room, or null when it names none.</param>
/// <param name="AgentName">Name of the assigned employee, or null when unassigned.</param>
public sealed record TicketRow(
    SupportTicket Ticket,
    string TypeName,
    CustomerSummary Customer,
    string? RoomNumber,
    string? AgentName);
