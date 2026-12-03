using Microsoft.AspNetCore.WebUtilities;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Builds links to the current page that keep its query string (filters, sort, tab) and change only some
/// keys, so a click on a sort header or a page button never loses the filters.
/// </summary>
public static class QueryLinks
{
    /// <summary>
    /// Current path and query with <paramref name="changes"/> applied; a null value removes the key.
    /// A key repeated in the URL (<c>?tag=a&amp;tag=b</c>) comes back once as <c>tag=a,b</c>; no page uses a
    /// repeated key yet, so this is kept simple until one does.
    /// </summary>
    public static string With(HttpRequest request, params (string Key, string? Value)[] changes)
    {
        Dictionary<string, string?> query = request.Query
            .ToDictionary(pair => pair.Key, pair => (string?)pair.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        foreach ((string key, string? value) in changes)
        {
            if (value is null)
            {
                query.Remove(key);
            }
            else
            {
                query[key] = value;
            }
        }

        return QueryHelpers.AddQueryString(request.Path, query);
    }
}
