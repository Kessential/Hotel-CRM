using System.Text.Json;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Data of one bar chart (B7). The page writes <see cref="ToJson"/> into the canvas attribute
/// <c>data-hc-chart</c>; <c>charts.js</c> reads it and draws with Chart.js, so no page writes chart code.
/// </summary>
/// <param name="Labels">One label per bar.</param>
/// <param name="Values">One value per bar.</param>
/// <param name="SeriesName">Name shown in the tooltip.</param>
/// <param name="Unit">Text after a value in the tooltip, e.g. " triệu đ" or "%".</param>
/// <param name="Horizontal">Bars from left to right (long labels such as campaign names).</param>
/// <param name="Max">Fixed top of the value axis, e.g. 100 for a percentage; null to fit the data.</param>
public sealed record ChartSpec(
    IReadOnlyList<string> Labels,
    IReadOnlyList<decimal> Values,
    string SeriesName,
    string Unit,
    bool Horizontal = false,
    decimal? Max = null)
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    /// <summary>The spec as camelCase JSON for the data attribute (Razor escapes the quotes).</summary>
    public string ToJson()
    {
        return JsonSerializer.Serialize(this, Web);
    }
}
