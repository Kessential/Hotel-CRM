using HotelCRM.Domain.Paging;

namespace HotelCRM.GUI.Ui;

/// <summary>Model of the partial <c>_SortHeader</c>: one sortable column of a list table.</summary>
/// <param name="Key">Sort key sent to the query, also the column name for the column chooser.</param>
/// <param name="Label">Column title.</param>
/// <param name="Current">Request of the page on screen, to show the arrow and flip the direction.</param>
/// <param name="Numeric">Right-aligned number column.</param>
public sealed record SortHeader(string Key, string Label, PageRequest Current, bool Numeric = false)
{
    /// <summary>Whether the list is sorted by this column now.</summary>
    public bool Active => string.Equals(Current.Sort, Key, StringComparison.OrdinalIgnoreCase);

    /// <summary>Value of aria-sort for screen readers.</summary>
    public string AriaSort => !Active ? "none" : Current.Descending ? "descending" : "ascending";
}
