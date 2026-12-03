using System.Globalization;
using HotelCRM.Domain.Paging;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// The query string keys of the shared table (PLAN 5.1: <c>?page=&amp;sort=</c>, plus <c>desc</c> for the
/// direction) and the one place that reads them, so every list page understands the same links.
/// </summary>
public static class TableQuery
{
    /// <summary>1-based page number.</summary>
    public const string PageKey = "page";

    /// <summary>Sort key of a column, e.g. "name".</summary>
    public const string SortKey = "sort";

    /// <summary>Present ("true") when the list is sorted from high to low.</summary>
    public const string DescendingKey = "desc";

    /// <summary>
    /// The page and order asked for by the current URL. A missing or unreadable value falls back to page 1,
    /// the query's default order, ascending; <see cref="PageRequest"/> then keeps the numbers in range.
    /// </summary>
    public static PageRequest Read(HttpRequest request, int size = PageRequest.DefaultSize)
    {
        int page = int.TryParse(request.Query[PageKey], NumberStyles.None, CultureInfo.InvariantCulture, out int p) ? p : 1;
        bool descending = bool.TryParse(request.Query[DescendingKey], out bool d) && d;
        return new PageRequest(page, size, request.Query[SortKey], descending);
    }
}
