namespace HotelCRM.Domain.Paging;

/// <summary>
/// One page of rows plus the number of rows on all pages, so the page can draw its page buttons with one
/// <c>COUNT(*)</c> instead of reading every row.
/// </summary>
/// <param name="Items">Rows of this page, already sorted.</param>
/// <param name="TotalCount">Rows matching the filter on all pages.</param>
/// <param name="Request">The request that produced this page.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, PageRequest Request)
{
    /// <summary>Number of pages; at least 1, so an empty list is "page 1 of 1".</summary>
    public int PageCount => Math.Max(1, (TotalCount + Request.Size - 1) / Request.Size);
}
