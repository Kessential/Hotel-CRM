namespace HotelCRM.BLL.Reporting;

/// <summary>A report ready to export. Column kinds decide the cell format (VND #,##0 right aligned, dd/MM/yyyy).</summary>
/// <param name="Title">Name of the report; also the base of the worksheet name.</param>
/// <param name="Subtitle">For example the date range of the filter; null leaves the line out.</param>
/// <param name="ExportedAt">Export time, from the caller's clock.</param>
/// <param name="Columns">Header and format of each column, left to right.</param>
/// <param name="Rows">One list of values per row, in column order; null is an empty cell.</param>
/// <param name="TotalRow">Totals in column order, or null for a report without a total row.</param>
public sealed record ReportTable(
    string Title,
    string? Subtitle,
    DateTime ExportedAt,
    IReadOnlyList<ReportColumn> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    IReadOnlyList<object?>? TotalRow);
