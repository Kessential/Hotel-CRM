using HotelCRM.Domain.Tickets.States;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// The stored values of a ticket: one row of <c>tickets</c>, with <c>State</c> already turned into its
/// state object by <see cref="TicketState.FromName"/>. The repository fills one and hands it to the
/// <c>Restore</c> method of the factory registered for <c>tickets.Type</c>, which rebuilds the ticket
/// exactly as it was saved without running the creation rules again.
/// </summary>
public sealed record TicketSnapshot(
    int Id,
    int CustomerId,
    int? RoomId,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketState State,
    int? AssignedAgentId,
    int CreatedById,
    DateTime CreatedAt,
    DateTime DueAt,
    DateTime? ResolvedAt,
    string? ResolutionNote,
    DateTime? ClosedAt);
