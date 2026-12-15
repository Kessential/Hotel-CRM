namespace HotelCRM.BLL.Reporting;

/// <summary>
/// Writes report tables to a stream. Declared and implemented by TV2 (<see cref="ExcelReportExporter"/>), used by
/// the report pages of both subsystems (R1-R5). Signature agreed 29/11 (07-thiet-ke-lop.md, section 6.3).
/// </summary>
public interface IReportExporter
{
    /// <summary>
    /// Writes one worksheet per table (title, subtitle, export time, column headers, rows, total row)
    /// to <paramref name="output"/>. R2 passes three tables.
    /// </summary>
    /// <param name="tables">At least one table.</param>
    /// <param name="output">Writable stream; the page passes a <see cref="MemoryStream"/> and returns it as a download.</param>
    void Export(IReadOnlyList<ReportTable> tables, Stream output);
}
