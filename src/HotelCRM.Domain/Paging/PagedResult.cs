namespace HotelCRM.Domain.Paging;

/// <summary>One page of rows plus the total row count, so the screen can draw the page buttons.</summary>
/// <param name="Items">Rows of this page, already sorted.</param>
/// <param name="TotalCount">Rows matching the filter on all pages.</param>
/// <param name="Request">The request that produced this page.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, PageRequest Request)
{
    /// <summary>Number of pages; at least 1 so an empty list still shows "Trang 1/1".</summary>
    public int PageCount => Math.Max(1, (TotalCount + Request.Size - 1) / Request.Size);
}
