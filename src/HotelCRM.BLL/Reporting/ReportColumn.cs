namespace HotelCRM.BLL.Reporting;

/// <summary>One column of a report.</summary>
/// <param name="Header">Vietnamese column title.</param>
/// <param name="Kind">How the cells of the column are formatted.</param>
public sealed record ReportColumn(string Header, ReportColumnKind Kind);
