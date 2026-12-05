namespace HotelCRM.Domain.Tickets;

/// <summary>
/// One ticket found by <see cref="ITicketRepository.Search"/>, with the name of the employee holding it, read
/// in the same statement. What only the customer subsystem knows is added by the service (<see cref="TicketRow"/>).
/// </summary>
/// <param name="Ticket">The ticket.</param>
/// <param name="AgentName">Full name of the assigned employee, or null when unassigned.</param>
public sealed record TicketMatch(SupportTicket Ticket, string? AgentName);
