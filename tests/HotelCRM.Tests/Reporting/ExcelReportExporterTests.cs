using ClosedXML.Excel;
using HotelCRM.BLL.Reporting;

namespace HotelCRM.Tests.Reporting;

/// <summary>
/// Writes a report to memory and reads the .xlsx back (P3, TV2). Short checks, not among the ten unit tests of
/// PLAN 5.8; expected cells are written by hand.
/// </summary>
public class ExcelReportExporterTests
{
    [Fact]
    public void Export_ReportWithSubtitleAndTotal_WritesHeadingColumnsRowsAndTotal()
    {
        // Arrange
        var table = new ReportTable(
            "Khách theo hạng",
            "Từ 01/11/2026 đến 22/11/2026",
            new DateTime(2026, 12, 4, 9, 5, 0),
            [new ReportColumn("Hạng", ReportColumnKind.Text), new ReportColumn("Tổng chi tiêu (đ)", ReportColumnKind.Money)],
            [["Silver", 1600000m], ["Gold", 3000000m]],
            ["Tổng", 4600000m]);

        // Act
        using XLWorkbook workbook = Export(table);

        // Assert: title, subtitle, export time, empty line, header (row 5), two rows, total.
        IXLWorksheet sheet = Assert.Single(workbook.Worksheets);
        Assert.Equal("Khách theo hạng", sheet.Cell("A1").GetString());
        Assert.Equal("Từ 01/11/2026 đến 22/11/2026", sheet.Cell("A2").GetString());
        Assert.Equal("Ngày xuất: 04/12/2026 09:05", sheet.Cell("A3").GetString());
        Assert.True(sheet.Cell("A4").IsEmpty());
        Assert.Equal("Hạng", sheet.Cell("A5").GetString());
        Assert.Equal("Tổng chi tiêu (đ)", sheet.Cell("B5").GetString());
        Assert.Equal("Gold", sheet.Cell("A7").GetString());
        Assert.Equal(3000000d, sheet.Cell("B7").GetDouble());
        Assert.Equal("Tổng", sheet.Cell("A8").GetString());
        Assert.Equal(4600000d, sheet.Cell("B8").GetDouble());
        Assert.True(sheet.Cell("B8").Style.Font.Bold);
    }

    [Fact]
    public void Export_EveryColumnKind_KeepsValueTypesAndSetsFormats()
    {
        // Arrange
        var table = new ReportTable(
            "Định dạng",
            null,
            new DateTime(2026, 12, 4),
            [
                new ReportColumn("Số lần ở", ReportColumnKind.Number),
                new ReportColumn("Điểm hài lòng", ReportColumnKind.Number),
                new ReportColumn("Chi tiêu (đ)", ReportColumnKind.Money),
                new ReportColumn("Ngày", ReportColumnKind.Date),
                new ReportColumn("Tỷ lệ", ReportColumnKind.Percent),
                new ReportColumn("Ghi chú", ReportColumnKind.Text),
            ],
            [[1500, 3.87m, 2200000m, new DateTime(2026, 11, 22), 0.4286m, null]],
            null);

        // Act
        using XLWorkbook workbook = Export(table);

        // Assert: no subtitle, so the header is on row 4 and the data on row 5.
        IXLWorksheet sheet = workbook.Worksheet(1);
        Assert.Equal("Số lần ở", sheet.Cell("A4").GetString());
        Assert.Equal(XLDataType.Number, sheet.Cell("A5").DataType);
        Assert.Equal("#,##0", sheet.Cell("A5").Style.NumberFormat.Format);
        Assert.Equal("#,##0.00", sheet.Cell("B5").Style.NumberFormat.Format);
        Assert.Equal("#,##0", sheet.Cell("C5").Style.NumberFormat.Format);
        Assert.Equal(XLAlignmentHorizontalValues.Right, sheet.Cell("C5").Style.Alignment.Horizontal);
        Assert.Equal(new DateTime(2026, 11, 22), sheet.Cell("D5").GetDateTime());
        Assert.Equal("dd/mm/yyyy", sheet.Cell("D5").Style.NumberFormat.Format);
        Assert.Equal(0.4286, sheet.Cell("E5").GetDouble());
        Assert.Equal("0.0%", sheet.Cell("E5").Style.NumberFormat.Format);
        Assert.True(sheet.Cell("F5").IsEmpty());
        Assert.True(sheet.Cell("A6").IsEmpty());
    }

    [Fact]
    public void Export_TextStartingWithEquals_StaysText()
    {
        // Arrange: a customer name typed as a formula.
        var table = new ReportTable(
            "Khách",
            null,
            new DateTime(2026, 12, 4),
            [new ReportColumn("Họ tên", ReportColumnKind.Text)],
            [["=1+1"]],
            null);

        // Act
        using XLWorkbook workbook = Export(table);

        // Assert
        IXLCell cell = workbook.Worksheet(1).Cell("A5");
        Assert.False(cell.HasFormula);
        Assert.Equal("=1+1", cell.GetString());
    }

    [Fact]
    public void Export_LongRepeatedAndReservedTitles_OneValidSheetNameEach()
    {
        // Arrange: three tables as R2 passes; Excel allows 31 characters, no "/" and no repeated name.
        ReportTable Table(string title) => new(
            title,
            null,
            new DateTime(2026, 12, 4),
            [new ReportColumn("Loại", ReportColumnKind.Text)],
            [],
            null);

        // Act
        using XLWorkbook workbook = Export(
            Table("Phiếu yêu cầu quá hạn theo loại phiếu"),
            Table("Phiếu yêu cầu quá hạn theo loại phiếu"),
            Table("Đúng hạn/quá hạn"));

        // Assert
        Assert.Equal(
            ["Phiếu yêu cầu quá hạn theo loại", "Phiếu yêu cầu quá hạn theo (2)", "Đúng hạn quá hạn"],
            workbook.Worksheets.Select(sheet => sheet.Name));
        Assert.Equal("Đúng hạn/quá hạn", workbook.Worksheet(3).Cell("A1").GetString());
    }

    private static XLWorkbook Export(params ReportTable[] tables)
    {
        var output = new MemoryStream();
        new ExcelReportExporter().Export(tables, output);
        output.Position = 0;
        return new XLWorkbook(output);
    }
}
