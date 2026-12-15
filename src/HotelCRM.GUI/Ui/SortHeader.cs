using HotelCRM.Domain.Paging;

namespace HotelCRM.GUI.Ui;

/// <summary>Model of the partial <c>_SortHeader</c>: the title cell of one sortable column.</summary>
/// <param name="Key">
/// Sort key sent in the URL; the page's query must list it among its allowed keys. Also names the column
/// for the column chooser (<c>data-col</c>), so the cells of that column carry the same value.
/// </param>
/// <param name="Label">Column title, e.g. "Họ tên" or "Tổng chi tiêu (đ)".</param>
/// <param name="Current">Request of the page on screen, to draw the arrow and flip the direction.</param>
/// <param name="Numeric">Right-aligned number or money column.</param>
/// <param name="HiddenByDefault">
/// Column the column chooser hides until the user picks columns for the table (09-giao-dien.md: "ẩn mặc định").
/// </param>
public sealed record SortHeader(
    string Key, string Label, PageRequest Current, bool Numeric = false, bool HiddenByDefault = false)
{
    /// <summary>Whether the list is sorted by this column now.</summary>
    public bool Active => string.Equals(Current.Sort, Key, StringComparison.OrdinalIgnoreCase);

    /// <summary>Value of <c>aria-sort</c>, so a screen reader says which column orders the list.</summary>
    public string AriaSort => !Active ? "none" : Current.Descending ? "descending" : "ascending";
}
