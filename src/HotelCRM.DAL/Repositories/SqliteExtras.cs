using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// What the customer repositories need beyond <c>SqliteValues</c>: date-only columns (<c>06-erd.md</c> 3.1:
/// <c>TEXT 'yyyy-MM-dd'</c> for dates of birth and booked dates), a list of Ids as one parameter, and a
/// "contains" pattern for LIKE.
/// </summary>
internal static class SqliteExtras
{
    /// <summary>Format of the date-only columns (DateOfBirth, CheckInDate, CheckOutDate).</summary>
    internal const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// Adds a list of Ids as one JSON array parameter. The SQL reads it with
    /// <c>IN (SELECT value FROM json_each($ids))</c>, so the statement text is the same for any number of Ids
    /// and no value is ever written into the SQL.
    /// </summary>
    internal static void AddIdList(this SqliteCommand command, string name, IEnumerable<int> ids)
    {
        command.Parameters.AddWithValue(name, JsonSerializer.Serialize(ids.Distinct()));
    }

    /// <summary>
    /// Adds the pattern of a "contains" search for <c>LIKE … ESCAPE '\'</c>. The user's %, _ and \ are escaped,
    /// so they are searched as plain characters instead of acting as wildcards.
    /// </summary>
    internal static void AddContainsPattern(this SqliteCommand command, string name, string keyword)
    {
        string escaped = keyword.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
        command.Parameters.AddWithValue(name, "%" + escaped + "%");
    }

    /// <summary>Adds a date-only value as text in <see cref="DateFormat"/> (time of day dropped); null becomes NULL.</summary>
    internal static void AddDateParameter(this SqliteCommand command, string name, DateTime? date)
    {
        object stored = date is { } value ? value.ToString(DateFormat, CultureInfo.InvariantCulture) : DBNull.Value;
        command.Parameters.AddWithValue(name, stored);
    }

    /// <summary>Reads a NOT NULL date-only column.</summary>
    internal static DateTime GetDate(this SqliteDataReader reader, string column)
    {
        return ParseDate(reader.GetString(reader.GetOrdinal(column)));
    }

    /// <summary>Reads a nullable date-only column.</summary>
    internal static DateTime? GetNullableDate(this SqliteDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : ParseDate(reader.GetString(ordinal));
    }

    // Exact format, as SqliteValues does for times: a wrong value fails loudly instead of becoming another date.
    private static DateTime ParseDate(string text)
    {
        return DateTime.ParseExact(text, DateFormat, CultureInfo.InvariantCulture);
    }
}
