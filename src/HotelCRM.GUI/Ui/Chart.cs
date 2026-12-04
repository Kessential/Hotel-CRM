using System.Globalization;
using System.Text.Json;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Model of the partial <c>_Chart</c> (09-giao-dien.md 1, "Biểu đồ"): the page model gives the numbers, the
/// browser draws them with Chart.js (<c>js/charts.js</c>). The partial also writes the legend as text and the
/// numbers as a table, so no reader depends on the colours alone.
/// <para>
/// Colours follow fixed rules, checked with a colour-blindness validator for the light theme:
/// plain series and slices take the three theme colours in a fixed order (navy, brass, teal; never cycled), a
/// fourth slice takes the grey "other" colour; a series with a <see cref="Tone"/> takes the fill of that tone.
/// Two measures with different units (R3: guests and spending) are two charts side by side, never one chart
/// with two value axes.
/// </para>
/// </summary>
public sealed class Chart
{
    // Three theme colours pass every pair check together; no fourth colour does, so a fourth slice is grey.
    private const int ThemeColours = 3;
    private const int MaxSlices = ThemeColours + 1;

    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>Creates the chart; the checks catch a page that builds it wrong, before anything is drawn.</summary>
    /// <param name="title">Title above the chart, with the unit when there is one, e.g. "Tổng chi tiêu theo hạng (đ)".</param>
    /// <param name="category">What the labels are, the first column of the table, e.g. "Hạng thành viên".</param>
    /// <param name="kind">The chart form.</param>
    /// <param name="labels">One label per bar or slice, e.g. the tier names.</param>
    /// <param name="series">The measures; one for a doughnut.</param>
    /// <exception cref="ArgumentException">
    /// No label; a series without one value per label; a doughnut without exactly one series or with more than
    /// four slices; or more than three plain series (fold the rest into "Khác" first).
    /// </exception>
    public Chart(string title, string category, ChartKind kind, IReadOnlyList<string> labels,
        IReadOnlyList<ChartSeries> series)
    {
        if (labels.Count == 0 || series.Count == 0)
        {
            throw new ArgumentException("A chart needs at least one label and one series.");
        }

        if (series.Any(s => s.Values.Count != labels.Count))
        {
            throw new ArgumentException("Every series needs one value per label.", nameof(series));
        }

        if (kind == ChartKind.Doughnut && (series.Count != 1 || labels.Count > MaxSlices))
        {
            throw new ArgumentException($"A doughnut has one series and at most {MaxSlices} slices.", nameof(series));
        }

        if (series.Count(s => s.Tone is null) > ThemeColours)
        {
            throw new ArgumentException($"At most {ThemeColours} series without a tone.", nameof(series));
        }

        Title = title;
        Category = category;
        Kind = kind;
        Labels = labels;
        Series = series;
    }

    /// <summary>Title above the chart; also the accessible name of the drawing.</summary>
    public string Title { get; }

    /// <summary>Heading of the label column of the table.</summary>
    public string Category { get; }

    /// <summary>The chart form.</summary>
    public ChartKind Kind { get; }

    /// <summary>One label per bar or slice.</summary>
    public IReadOnlyList<string> Labels { get; }

    /// <summary>The measures, in legend order (bottom to top in a stacked bar).</summary>
    public IReadOnlyList<ChartSeries> Series { get; }

    /// <summary>
    /// Entries of the text legend: the slices of a doughnut, or the series when there are two or more.
    /// A single bar series has none: the title names it.
    /// </summary>
    public IReadOnlyList<(string Name, string Colour)> Legend =>
        Kind == ChartKind.Doughnut ? Labels.Select((label, i) => (label, SlotColour(i))).ToList()
        : Series.Count > 1 ? Series.Select((s, i) => (s.Name, SeriesColour(s, i))).ToList()
        : [];

    /// <summary>What js/charts.js reads from the canvas: the form, labels, values and colour keys.</summary>
    public string ToJson()
    {
        return JsonSerializer.Serialize(new
        {
            kind = Kind.ToString().ToLowerInvariant(),
            labels = Labels,
            series = Series.Select((s, i) => new { name = s.Name, values = s.Values, colour = SeriesColour(s, i) }),
            slices = Kind == ChartKind.Doughnut ? Labels.Select((_, i) => SlotColour(i)) : null,
        });
    }

    /// <summary>A value as the table shows it: thousands separators, up to two decimals (3,87; 2.200.000).</summary>
    public static string FormatValue(decimal value)
    {
        return value.ToString("#,##0.##", Vietnamese);
    }

    // Colour keys are the suffixes of the --hc-chart-* variables in site.css.
    private string SeriesColour(ChartSeries series, int index)
    {
        if (series.Tone is Tone tone)
        {
            return "tone-" + tone.ToString().ToLowerInvariant();
        }

        // Plain series take the theme colours in their own order, skipping the toned ones.
        int plainIndex = Series.Take(index).Count(s => s.Tone is null);
        return SlotColour(plainIndex);
    }

    private static string SlotColour(int index)
    {
        return index < ThemeColours ? (index + 1).ToString(CultureInfo.InvariantCulture) : "other";
    }
}
