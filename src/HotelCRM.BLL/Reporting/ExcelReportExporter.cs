using System.Globalization;
using ClosedXML.Excel;

namespace HotelCRM.BLL.Reporting;

/// <summary>
/// Writes reports as .xlsx with ClosedXML, one worksheet per table. Values stay numbers and dates in the file, only
/// their format is set, so the manager can still sum and sort them in Excel. A text value is always stored as text,
/// even when it starts with "=", so data typed by a user never runs as a formula. Keeps no state.
/// </summary>
public sealed class ExcelReportExporter : IReportExporter
{
    // Limits Excel puts on worksheet names.
    private const int MaxSheetNameLength = 31;
    private static readonly char[] ForbiddenSheetNameChars = ['[', ']', ':', '*', '?', '/', '\\', '\''];

    /// <inheritdoc />
    public void Export(IReadOnlyList<ReportTable> tables, Stream output)
    {
        using var workbook = new XLWorkbook();
        foreach (ReportTable table in tables)
        {
            Write(workbook.AddWorksheet(SheetName(workbook, table.Title)), table);
        }

        workbook.SaveAs(output);
    }

    // Excel refuses a workbook with a long, reserved or repeated sheet name. The full title is still in cell A1.
    private static string SheetName(XLWorkbook workbook, string title)
    {
        string cleaned = string.Join(' ', title.Split(ForbiddenSheetNameChars, StringSplitOptions.RemoveEmptyEntries));
        string name = Cut(cleaned, MaxSheetNameLength);
        for (int copy = 2; workbook.Worksheets.Contains(name); copy++)
        {
            string suffix = $" ({copy})";
            name = Cut(cleaned, MaxSheetNameLength - suffix.Length) + suffix;
        }

        return name;
    }

    private static string Cut(string text, int length)
    {
        return text.Length <= length ? text : text[..length].TrimEnd();
    }

    private static void Write(IXLWorksheet sheet, ReportTable table)
    {
        int row = 1;
        sheet.Cell(row, 1).Value = table.Title;
        sheet.Cell(row, 1).Style.Font.SetBold().Font.SetFontSize(14);
        if (table.Subtitle is not null)
        {
            sheet.Cell(++row, 1).Value = table.Subtitle;
        }

        sheet.Cell(++row, 1).Value =
            "Ngày xuất: " + table.ExportedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

        // One empty line, then the headers; they stay on screen while the rows scroll.
        int headerRow = row + 2;
        for (int column = 0; column < table.Columns.Count; column++)
        {
            IXLCell cell = sheet.Cell(headerRow, column + 1);
            cell.Value = table.Columns[column].Header;
            cell.Style.Font.SetBold();
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#DCE3F0");
            cell.Style.Alignment.Horizontal = Alignment(table.Columns[column].Kind);
        }

        sheet.SheetView.FreezeRows(headerRow);
        row = headerRow;
        foreach (IReadOnlyList<object?> values in table.Rows)
        {
            WriteRow(sheet, ++row, table.Columns, values);
        }

        if (table.TotalRow is not null)
        {
            WriteRow(sheet, ++row, table.Columns, table.TotalRow);
            IXLRange total = sheet.Range(row, 1, row, table.Columns.Count);
            total.Style.Font.SetBold();
            total.Style.Border.TopBorder = XLBorderStyleValues.Thin;
        }

        // Widths follow the table only: the long title in A1 must not stretch the first column.
        for (int column = 1; column <= table.Columns.Count; column++)
        {
            sheet.Column(column).AdjustToContents(headerRow, row);
        }
    }

    private static void WriteRow(
        IXLWorksheet sheet, int row, IReadOnlyList<ReportColumn> columns, IReadOnlyList<object?> values)
    {
        for (int column = 0; column < values.Count; column++)
        {
            IXLCell cell = sheet.Cell(row, column + 1);
            // Keeps the type of the value (number, date, text); null gives an empty cell.
            cell.Value = XLCellValue.FromObject(values[column], CultureInfo.InvariantCulture);
            cell.Style.Alignment.Horizontal = Alignment(columns[column].Kind);
            string? format = Format(columns[column].Kind, values[column]);
            if (format is not null)
            {
                cell.Style.NumberFormat.Format = format;
            }
        }
    }

    // Excel number formats; the separators shown follow the regional settings of the machine that opens the file.
    private static string? Format(ReportColumnKind kind, object? value)
    {
        return kind switch
        {
            ReportColumnKind.Number => value is decimal or double ? "#,##0.00" : "#,##0",
            ReportColumnKind.Money => "#,##0",
            ReportColumnKind.Date => "dd/mm/yyyy",
            ReportColumnKind.Percent => "0.0%",
            _ => null,
        };
    }

    private static XLAlignmentHorizontalValues Alignment(ReportColumnKind kind)
    {
        return kind switch
        {
            ReportColumnKind.Text => XLAlignmentHorizontalValues.Left,
            ReportColumnKind.Date => XLAlignmentHorizontalValues.Center,
            _ => XLAlignmentHorizontalValues.Right,
        };
    }
}
