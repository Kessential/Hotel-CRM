namespace HotelCRM.Domain.Interfaces;

/// <summary>Ticket figures of one customer (L6), in every status.</summary>
/// <param name="Total">Tickets of the customer.</param>
/// <param name="Complaints">Of which complaint tickets.</param>
public sealed record TicketCounts(int Total, int Complaints);
