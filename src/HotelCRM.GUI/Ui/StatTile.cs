namespace HotelCRM.GUI.Ui;

/// <summary>
/// Model of the partial <c>_StatTile</c>: one figure in the strip of figures of the home page. The page computes the numbers when it loads and formats them with <see cref="Fmt"/>; nothing
/// here is stored (09-giao-dien.md 1, "Master-Detail").
/// </summary>
/// <param name="Label">What the figure counts, e.g. "Phiếu yêu cầu chưa đóng".</param>
/// <param name="Value">The figure, already formatted, e.g. "12", "4,10/5", "2.200.000".</param>
/// <param name="Icon">Not drawn any more; kept until the pages that still pass it are redesigned.</param>
/// <param name="Note">Second line under the figure, e.g. "3 phiếu quá hạn SLA"; null for none.</param>
/// <param name="NoteTone">
/// Colour of the note: <see cref="Tone.Danger"/> when it reports a problem (e.g. late tickets), so it
/// stands out; <see cref="Tone.Neutral"/> otherwise.
/// </param>
public sealed record StatTile(string Label, string Value, string? Icon = null, string? Note = null, Tone NoteTone = Tone.Neutral);
