namespace HotelCRM.Domain.Tickets;

/// <summary>One line of the "Việc cần làm" block of frm001; it opens frm104 on the ticket.</summary>
/// <param name="Ticket">The ticket (number, title, deadline for the SLA label).</param>
/// <param name="Reason">Why it is listed.</param>
/// <param name="CustomerName">Name of the customer.</param>
public sealed record TodoTicketRow(SupportTicket Ticket, TodoReason Reason, string CustomerName);
