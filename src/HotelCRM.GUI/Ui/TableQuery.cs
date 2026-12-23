using System.Globalization;
using HotelCRM.Domain.Paging;
using Microsoft.AspNetCore.Mvc;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// The query string keys of the shared table (<c>?p=&amp;sort=</c>, plus <c>desc</c> for the direction) and
/// the one place that reads them, so every list page understands the same links.
/// </summary>
public static class TableQuery
{
    /// <summary>
    /// 1-based page number. Not "page": Razor Pages uses that route value for the page's own path, so a form or
    /// redirect that carries the list's query string would overwrite it and lose its address.
    /// </summary>
    public const string PageKey = "p";

    /// <summary>Sort key of a column, e.g. "name".</summary>
    public const string SortKey = "sort";

    /// <summary>Present ("true") when the list is sorted from high to low.</summary>
    public const string DescendingKey = "desc";

    /// <summary>Key of the tab a page with tabs in its address shows (frm207).</summary>
    public const string TabKey = "tab";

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

    /// <summary>
    /// A redirect to the last page when the URL asks for one past it, e.g. after the only row of the last page
    /// has left the filtered list. Null when the page on screen exists, and for a POST that shows its page again.
    /// </summary>
    public static IActionResult? PastLastPage<T>(HttpRequest request, PagedResult<T>? result)
    {
        if (result is null || result.Request.Page <= result.PageCount || !HttpMethods.IsGet(request.Method))
        {
            return null;
        }

        return new LocalRedirectResult(
            QueryLinks.With(request, (PageKey, result.PageCount.ToString(CultureInfo.InvariantCulture))));
    }
}
