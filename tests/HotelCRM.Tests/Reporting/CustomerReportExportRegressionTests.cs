using ClosedXML.Excel;
using HotelCRM.BLL.Reporting;

namespace HotelCRM.Tests.Reporting;

public class CustomerReportExportRegressionTests
{
    [Fact]
    public void Export_TierPointsBeyondInt32_KeepsNumericRowsAndTotal()
    {
        var table = new ReportTable(
            "Khách theo hạng", "Tất cả", new DateTime(2026, 12, 22),
            [
                new ReportColumn("Hạng", ReportColumnKind.Text),
                new ReportColumn("Điểm đã tích", ReportColumnKind.Number),
                new ReportColumn("Điểm đã đổi", ReportColumnKind.Number),
            ],
            [["Gold", 800000000L, 0L], ["VIP", 2400000000L, 2200000000L]],
            ["Tổng", 3200000000L, 2200000000L]);

        using var output = new MemoryStream();
        new ExcelReportExporter().Export([table], output);
        output.Position = 0;
        using var workbook = new XLWorkbook(output);
        IXLWorksheet sheet = Assert.Single(workbook.Worksheets);

        Assert.Equal(2400000000d, sheet.Cell("B7").GetDouble());
        Assert.Equal(2200000000d, sheet.Cell("C7").GetDouble());
        Assert.Equal(3200000000d, sheet.Cell("B8").GetDouble());
        Assert.Equal(2200000000d, sheet.Cell("C8").GetDouble());
        Assert.All(sheet.Range("B7:C8").Cells(), cell => Assert.Equal("#,##0", cell.Style.NumberFormat.Format));
    }

    [Fact]
    public void Export_RatesAndMissingScores_PreservesFractionsAndBlankCells()
    {
        var table = new ReportTable(
            "Kiểm tra định dạng", "Tất cả", new DateTime(2026, 12, 22),
            [
                new ReportColumn("Tỷ lệ phản hồi", ReportColumnKind.Percent),
                new ReportColumn("Điểm hài lòng TB", ReportColumnKind.Number),
            ],
            [[2m / 3m, null], [0m, 4.1m]],
            [8m / 11m, 4.1m]);

        using var output = new MemoryStream();
        new ExcelReportExporter().Export([table], output);
        output.Position = 0;
        using var workbook = new XLWorkbook(output);
        IXLWorksheet sheet = Assert.Single(workbook.Worksheets);

        Assert.Equal(2d / 3d, sheet.Cell("A6").GetDouble(), 12);
        Assert.Equal(0d, sheet.Cell("A7").GetDouble());
        Assert.Equal(8d / 11d, sheet.Cell("A8").GetDouble(), 12);
        Assert.Equal("0.0%", sheet.Cell("A8").Style.NumberFormat.Format);
        Assert.True(sheet.Cell("B6").IsEmpty());
        Assert.Equal(4.1d, sheet.Cell("B7").GetDouble());
        Assert.Equal("#,##0.00", sheet.Cell("B7").Style.NumberFormat.Format);
    }
}
