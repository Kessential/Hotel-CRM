using HotelCRM.Domain.Common;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Sqlite;

/// <summary>
/// <c>hc_fold(text)</c> for searches that ignore case and accents (<see cref="SearchText.Fold"/>). SQLite's own LIKE only
/// knows the case of A-Z, so "điều hòa" did not find "Điều hòa".
/// </summary>
internal static class SqliteFold
{
    /// <summary>
    /// Makes hc_fold known to the command's connection. The function belongs to the connection, which the statements of
    /// one unit of work share; registering it again replaces it.
    /// </summary>
    public static void AddFoldFunction(this SqliteCommand command)
    {
        command.Connection!.CreateFunction<string?, string?>(
            "hc_fold", text => text is null ? null : SearchText.Fold(text), isDeterministic: true);
    }
}
