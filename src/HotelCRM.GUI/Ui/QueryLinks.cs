using Microsoft.AspNetCore.WebUtilities;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Builds links to the current page that keep the query string (filters, sort, tab) and change only
/// some keys. Sort headers and page buttons use it so a click never loses the filters.
/// </summary>
public static class QueryLinks
{
    /// <summary>Current path and query with <paramref name="changes"/> applied; a null value removes the key.</summary>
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
