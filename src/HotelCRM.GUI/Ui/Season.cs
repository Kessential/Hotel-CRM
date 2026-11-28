namespace HotelCRM.GUI.Ui;

/// <summary>
/// One decorated season (Tết, Giáng sinh…), declared in appsettings.json under "Seasons:List".
/// <see cref="Key"/> picks the ornament <c>wwwroot/img/seasons/{Key}.svg</c> and the colours in site.css.
/// </summary>
/// <param name="Key">Short name used in CSS and in the preview link, e.g. "tet".</param>
/// <param name="Name">Name shown on the banner, e.g. "Tết Nguyên đán".</param>
/// <param name="Greeting">Line under the name on the banner.</param>
/// <param name="From">First day, "MM-dd". Lunar holidays (Tết, Trung thu) are updated each year in the settings.</param>
/// <param name="To">Last day, "MM-dd"; may be before <paramref name="From"/> for a season that crosses the new year.</param>
public sealed record Season(string Key, string Name, string Greeting, string From, string To);
