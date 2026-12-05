using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Services;

/// <summary>Everything frm104 shows about one ticket (UC04, BM2).</summary>
/// <param name="Ticket">The ticket itself (header, state, deadline).</param>
/// <param name="TypeName">Kind of ticket as users read it: Khiếu nại, Yêu cầu dịch vụ, Sửa chữa.</param>
/// <param name="Customer">Name, phone and tier of the customer.</param>
/// <param name="SlaProfile">SLA figures of the customer's tier now (tab Khách hàng).</param>
/// <param name="RoomNumber">Number of the ticket's room, or null when it names none.</param>
/// <param name="ActiveRooms">Rooms the customer is staying in now, room Id → room number.</param>
/// <param name="AssignedAgentName">Name of the assigned agent, or null when unassigned.</param>
/// <param name="Log">Handling log, newest first.</param>
/// <param name="Agents">Active agents with their load, for the "Giao cho" box.</param>
/// <param name="ReopenDeadline">Last moment the ticket can be reopened (Q1), or null when it was never resolved.</param>
public sealed record TicketDetail(
    SupportTicket Ticket,
    string TypeName,
    CustomerSummary Customer,
    CustomerSlaProfile SlaProfile,
    string? RoomNumber,
    IReadOnlyDictionary<int, string> ActiveRooms,
    string? AssignedAgentName,
    IReadOnlyList<TicketLogRow> Log,
    IReadOnlyList<AgentLoadRow> Agents,
    DateTime? ReopenDeadline);
