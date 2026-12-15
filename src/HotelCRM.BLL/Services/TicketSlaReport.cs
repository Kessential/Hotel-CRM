namespace HotelCRM.BLL.Services;

/// <summary>R2 of frm106: the three grouped tables and the total line they all share (<c>10-kiem-thu.md</c> 4.3).</summary>
/// <param name="ByType">One line per ticket type that has tickets, in the order the types are registered.</param>
/// <param name="ByMonth">One line per month of creation that has tickets, oldest first.</param>
/// <param name="ByTier">One line per current tier that has tickets, Standard to VIP.</param>
/// <param name="Total">The whole result: the same total under each of the three tables.</param>
public sealed record TicketSlaReport(
    IReadOnlyList<SlaGroupRow> ByType,
    IReadOnlyList<SlaGroupRow> ByMonth,
    IReadOnlyList<SlaGroupRow> ByTier,
    SlaGroupRow Total);
