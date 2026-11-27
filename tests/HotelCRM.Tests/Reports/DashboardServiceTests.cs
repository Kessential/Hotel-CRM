using HotelCRM.Business.Reporting;
using HotelCRM.Business.Services;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Reports;

/// <summary>
/// TC2-13: dashboard 360 (R5, L6) against the hand-computed table in <c>10-kiem-thu.md</c> section 5,
/// with TV1's figures coming from <see cref="FakeCustomerCareStats"/>.
/// </summary>
public class DashboardServiceTests
{
    // Bookings B1..B6 of the hand table; B3 (cancelled) and B5 (in house) are not checked out.
    private const int B1 = 1, B2 = 2, B4 = 4, B6 = 6;

    private readonly FakeCustomerReportQuery _query = new();
    private readonly FakeCustomerCareStats _care = new();

    public DashboardServiceTests()
    {
        _query.Dashboard.Add(new DashboardSourceRow(1, "An", "Standard", 2, 6_600_000m, [B1, B2]));
        _query.Dashboard.Add(new DashboardSourceRow(2, "Bình", "Standard", 2, 1_600_000m, [B4, B6]));
        _query.Dashboard.Add(new DashboardSourceRow(3, "Chi", "Standard", 0, 0m, []));
        _care.SetTickets(1, 3, 1);
        _care.SetTickets(2, 2, 2);
        _care.SetSurvey(B1, 4.60m); // 5, 4, 5, 4, 5
        _care.SetSurvey(B2, 4.00m); // 4, 4, 3, 4, 5
        _care.SetSurvey(B6, 3.00m); // 3, 3, 3, 3, 3 (B4's survey is still pending, so TV1 leaves it out)
    }

    [Fact]
    public void GetDashboard_HandTable_RowsMatchSection53()
    {
        Dashboard360 result = new DashboardService(_query, _care).GetDashboard();

        Customer360Row an = result.Rows.Single(r => r.CustomerId == 1);
        Customer360Row binh = result.Rows.Single(r => r.CustomerId == 2);
        Customer360Row chi = result.Rows.Single(r => r.CustomerId == 3);
        Assert.Equal((3, 1, 4.30m), (an.TicketCount, an.ComplaintCount, an.AverageSatisfaction));
        Assert.Equal((2, 2, 3.00m), (binh.TicketCount, binh.ComplaintCount, binh.AverageSatisfaction));
        Assert.Equal((0, 0, (decimal?)null), (chi.TicketCount, chi.ComplaintCount, chi.AverageSatisfaction));
    }

    [Fact]
    public void GetDashboard_HandTable_TotalAveragesEverySurveyNotTheRows()
    {
        Dashboard360 result = new DashboardService(_query, _care).GetDashboard();

        Assert.Equal(4, result.TotalStays);
        Assert.Equal(8_200_000m, result.TotalSpent);
        Assert.Equal(5, result.TotalTickets);
        Assert.Equal(3, result.TotalComplaints);
        // (4.60 + 4.00 + 3.00) / 3 = 3.8667, shown as 3,87; the mean of the rows would be (4.30 + 3.00) / 2 = 3.65.
        Assert.Equal(3.87m, Math.Round(result.OverallSatisfaction!.Value, 2));
    }

    [Fact]
    public void GetDashboard_ManyCustomers_AsksTv1OnceForEachFigure()
    {
        new DashboardService(_query, _care).GetDashboard();

        Assert.Equal(1, _care.TicketCalls);
        Assert.Equal(1, _care.SurveyCalls);
    }
}
