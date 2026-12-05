namespace HotelCRM.Domain.Tickets;

/// <summary>
/// R2 raw figures: the tickets of one type, one month of creation and one customer, split into the four groups of
/// <c>10-kiem-thu.md</c> 4.1. The service adds them up by type, by month and by the customer's tier; the tier
/// belongs to the customer subsystem, so the database cannot group by it.
/// </summary>
/// <param name="Type">Value of <c>tickets.Type</c>.</param>
/// <param name="Year">Year of <c>CreatedAt</c>.</param>
/// <param name="Month">Month of <c>CreatedAt</c>, 1 to 12.</param>
/// <param name="CustomerId">Customer of the tickets.</param>
/// <param name="ResolvedOnTime">Resolved or Closed, latest resolution no later than the deadline.</param>
/// <param name="ResolvedLate">Resolved or Closed, latest resolution after the deadline.</param>
/// <param name="OpenOnTime">Open or InProgress, deadline not passed yet.</param>
/// <param name="OpenOverdue">Open or InProgress, deadline passed (a reopened ticket too, whatever its old resolution).</param>
public sealed record TicketSlaCount(
    string Type,
    int Year,
    int Month,
    int CustomerId,
    int ResolvedOnTime,
    int ResolvedLate,
    int OpenOnTime,
    int OpenOverdue);
