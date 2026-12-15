using HotelCRM.Domain.Paging;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// One page of the ticket search and the figure of the counting line above the grid ("n dòng · m trễ hoặc quá
/// hạn"). Both counts cover every ticket matching the filter, not only the page. The repository returns it
/// with <see cref="TicketMatch"/> rows, the service with <see cref="TicketRow"/> rows.
/// </summary>
/// <param name="Rows">Rows of the page and the number of matching tickets.</param>
/// <param name="OverdueCount">Matching tickets that missed their deadline (Q3).</param>
public sealed record TicketSearchResult<TRow>(PagedResult<TRow> Rows, int OverdueCount);
