using System.Globalization;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Picks the decorated season of a day. "Seasons:Active" in appsettings.json is "auto" (by the date ranges),
/// "none", or one key to force a season. A new season is one entry in the settings, one SVG and one CSS block:
/// no code changes.
/// </summary>
public sealed class SeasonCalendar
{
    /// <summary>Value of "Seasons:Active" that chooses by date.</summary>
    public const string Auto = "auto";

    private readonly IReadOnlyList<(Season Season, int From, int To)> _seasons;
    private readonly string _active;

    /// <summary>Checks the dates once at start-up, so a typo in the settings stops the app with a clear message.</summary>
    /// <exception cref="InvalidOperationException">A date is not "MM-dd".</exception>
    public SeasonCalendar(IReadOnlyList<Season> seasons, string? active)
    {
        _seasons = seasons.Select(s => (s, MonthDay(s.From, s.Key), MonthDay(s.To, s.Key))).ToList();
        _active = string.IsNullOrWhiteSpace(active) ? Auto : active.Trim();
    }

    /// <summary>Every configured season, for the preview links.</summary>
    public IEnumerable<Season> All => _seasons.Select(s => s.Season);

    /// <summary>
    /// The season to show on <paramref name="today"/>, or null. <paramref name="preview"/> (from <c>?season=</c>)
    /// shows one configured season for that page only, e.g. to present the Tết look in November.
    /// </summary>
    public Season? For(DateTime today, string? preview = null)
    {
        string choice = string.IsNullOrWhiteSpace(preview) ? _active : preview;
        if (!string.Equals(choice, Auto, StringComparison.OrdinalIgnoreCase))
        {
            return _seasons.FirstOrDefault(s => string.Equals(s.Season.Key, choice, StringComparison.OrdinalIgnoreCase)).Season;
        }

        int day = today.Month * 100 + today.Day;
        return _seasons.FirstOrDefault(s => s.From <= s.To ? day >= s.From && day <= s.To : day >= s.From || day <= s.To).Season;
    }

    /// <summary>"12-24" gives 1224, so ranges compare as numbers.</summary>
    private static int MonthDay(string value, string key)
    {
        if (!DateTime.TryParseExact("2000-" + value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
        {
            throw new InvalidOperationException($"appsettings.json: ngày \"{value}\" của dịp \"{key}\" phải có dạng MM-dd.");
        }

        return d.Month * 100 + d.Day;
    }
}
