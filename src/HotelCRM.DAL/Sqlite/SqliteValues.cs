using System.Globalization;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Sqlite;

/// <summary>
/// Converts between C# values and the column conventions of <c>schema.sql</c> (<c>06-erd.md</c> section 2):
/// times are <c>TEXT 'yyyy-MM-dd HH:mm:ss'</c>, NULL is <see cref="DBNull"/>, and columns are read by name.
/// Shared by every repository of both members, so all of them store times the same way.
/// </summary>
internal static class SqliteValues
{
    /// <summary>Format of every time column; sorts as text in time order, so <c>CHECK (DueAt &gt; CreatedAt)</c> works.</summary>
    internal const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";

    /// <summary>
    /// Adds a parameter: null becomes NULL, a <see cref="DateTime"/> becomes text in <see cref="DateTimeFormat"/>
    /// (seconds kept, fractions dropped), anything else is passed as it is.
    /// </summary>
    internal static void AddParameter(this SqliteCommand command, string name, object? value)
    {
        object stored = value switch
        {
            null => DBNull.Value,
            DateTime time => time.ToString(DateTimeFormat, CultureInfo.InvariantCulture),
            _ => value,
        };
        command.Parameters.AddWithValue(name, stored);
    }

    /// <summary>Reads a NOT NULL integer column.</summary>
    internal static int GetInt32(this SqliteDataReader reader, string column)
    {
        return reader.GetInt32(reader.GetOrdinal(column));
    }

    /// <summary>Reads a nullable integer column.</summary>
    internal static int? GetNullableInt32(this SqliteDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
    }

    /// <summary>Reads a NOT NULL text column.</summary>
    internal static string GetString(this SqliteDataReader reader, string column)
    {
        return reader.GetString(reader.GetOrdinal(column));
    }

    /// <summary>Reads a nullable text column.</summary>
    internal static string? GetNullableString(this SqliteDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    /// <summary>Reads a NOT NULL time column written in <see cref="DateTimeFormat"/>.</summary>
    internal static DateTime GetDateTime(this SqliteDataReader reader, string column)
    {
        return ParseDateTime(reader.GetString(reader.GetOrdinal(column)));
    }

    /// <summary>Reads a nullable time column written in <see cref="DateTimeFormat"/>.</summary>
    internal static DateTime? GetNullableDateTime(this SqliteDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : ParseDateTime(reader.GetString(ordinal));
    }

    // Exact format, invariant culture: the same text on every machine, and a wrong value fails loudly
    // (FormatException) instead of being read as another date.
    private static DateTime ParseDateTime(string text)
    {
        return DateTime.ParseExact(text, DateTimeFormat, CultureInfo.InvariantCulture);
    }
}
