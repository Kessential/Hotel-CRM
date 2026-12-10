namespace HotelCRM.BLL.Services;

/// <summary>
/// One line of an R2 table (by type, by month or by tier) or its total line (<c>10-kiem-thu.md</c> 4.1). Only the
/// four group counts are stored; every other column is derived from them, so a total line built by adding the
/// counts gets its rate as total late / total tickets, never as a mean of the line rates.
/// </summary>
/// <param name="Label">Type name, month "MM/yyyy", tier name, or "Tổng".</param>
/// <param name="ResolvedOnTime">Resolved or Closed no later than the deadline.</param>
/// <param name="ResolvedLate">Resolved or Closed after the deadline.</param>
/// <param name="OpenOnTime">Open or InProgress, deadline not passed.</param>
/// <param name="OpenOverdue">Open or InProgress, deadline passed.</param>
public sealed record SlaGroupRow(string Label, int ResolvedOnTime, int ResolvedLate, int OpenOnTime, int OpenOverdue)
{
    /// <summary>Tickets of the line.</summary>
    public int TicketCount => ResolvedOnTime + ResolvedLate + OpenOnTime + OpenOverdue;

    /// <summary>Q3: tickets late, resolved late or still open past the deadline.</summary>
    public int LateCount => ResolvedLate + OpenOverdue;

    /// <summary>Late / tickets, from 0 to 1; 0 for a line without tickets.</summary>
    public decimal LateRate => TicketCount == 0 ? 0m : (decimal)LateCount / TicketCount;
}
