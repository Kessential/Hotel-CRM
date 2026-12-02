namespace HotelCRM.Domain.Interfaces;

/// <summary>Ticket figures of one customer, returned by <see cref="ICustomerCareStats.GetTicketCounts"/>.</summary>
/// <param name="Total">Number of tickets of the customer, in any state.</param>
/// <param name="Complaints">How many of them are complaint tickets.</param>
public sealed record TicketCounts(int Total, int Complaints);
