namespace HotelCRM.GUI.Ui;

/// <summary>One measure of a <see cref="Chart"/>: one value per label, in the order of the labels.</summary>
/// <param name="Name">What the values count, shown in the legend and the tooltip, e.g. "Đúng hạn".</param>
/// <param name="Values">One value per label of the chart.</param>
/// <param name="Tone">
/// Colour by meaning for a status series (R2: on time <see cref="Ui.Tone.Success"/>, late
/// <see cref="Ui.Tone.Warning"/>, …). Null for a plain series, which takes the next colour of the fixed order.
/// </param>
public sealed record ChartSeries(string Name, IReadOnlyList<decimal> Values, Tone? Tone = null);
