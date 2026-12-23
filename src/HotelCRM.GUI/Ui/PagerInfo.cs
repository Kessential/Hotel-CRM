using HotelCRM.Domain.Paging;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Model of the partial <c>_Pager</c>. A plain record because a partial view cannot take the generic
/// <see cref="PagedResult{T}"/>.
/// </summary>
/// <param name="Page">Page on screen.</param>
/// <param name="PageCount">Number of pages.</param>
/// <param name="First">Number of the first row on screen (0 when the list is empty).</param>
/// <param name="Last">Number of the last row on screen.</param>
/// <param name="TotalCount">Rows on all pages.</param>
/// <param name="Note">Something more to say about all the rows, after the total; null for nothing.</param>
public sealed record PagerInfo(int Page, int PageCount, int First, int Last, int TotalCount, string? Note = null)
{
    /// <summary>
    /// Takes the numbers of any result page. A page past the last one (a hand-edited URL) has no rows, so it
    /// shows "0–0" and its "previous" button leads to the last page.
    /// </summary>
    public static PagerInfo From<T>(PagedResult<T> result, string? note = null)
    {
        int count = result.Items.Count;
        int first = count == 0 ? 0 : result.Request.Skip + 1;
        int last = count == 0 ? 0 : result.Request.Skip + count;
        return new PagerInfo(result.Request.Page, result.PageCount, first, last, result.TotalCount, note);
    }

    /// <summary>Target of the "previous" button: the page before, or the last page when past the end.</summary>
    public int PreviousPage => Math.Min(Page - 1, PageCount);
}
