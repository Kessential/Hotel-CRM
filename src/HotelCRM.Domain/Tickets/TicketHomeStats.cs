namespace HotelCRM.Domain.Tickets;

/// <summary>
/// The ticket figures of the home page (frm001, <c>09-giao-dien.md</c> 2.2): the two ticket tiles and the
/// chart by type. Counted by the database, never stored.
/// </summary>
/// <param name="NotClosedCount">Tickets that are Open, InProgress or Resolved.</param>
/// <param name="OverdueCount">Open or InProgress tickets whose deadline has passed (Q3).</param>
/// <param name="ResolvedCount">Resolved or Closed tickets whose latest resolution is in the period.</param>
/// <param name="ResolvedOnTimeCount">Those of <paramref name="ResolvedCount"/> resolved no later than their deadline.</param>
/// <param name="CountByType">Value of <c>tickets.Type</c> → number of tickets in every state; a type without tickets is absent.</param>
public sealed record TicketHomeStats(
    int NotClosedCount,
    int OverdueCount,
    int ResolvedCount,
    int ResolvedOnTimeCount,
    IReadOnlyDictionary<string, int> CountByType);
