using HotelCRM.BLL.Services;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Surveys;
using HotelCRM.Tests.Fakes;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Surveys;

/// <summary>frm105: what <see cref="SurveyService.GetPending"/> asks for and adds to the surveys.</summary>
public class SurveyListTests
{
    private static readonly DateTime _now = new(2026, 11, 20, 9, 0, 0);

    private readonly FakeSurveyRepository _surveys = new();
    private readonly FakeStayLookup _stays = new();

    [Fact]
    public void GetPending_Filter_AsksTheRepositoryAndTheStaysOnce()
    {
        // Arrange
        PutPending(1, bookingId: 15, new DateTime(2026, 11, 19, 11, 0, 0), "Trần Minh Đức");
        PutPending(2, bookingId: 16, new DateTime(2026, 11, 18, 11, 0, 0), "Nguyễn Thị Lan");
        SurveyFilter filter = new(SurveyStatus.Pending, From: new DateTime(2026, 11, 1), To: new DateTime(2026, 11, 30));

        // Act
        IReadOnlyList<SurveyRow> rows = Service().GetPending(TicketTestData.An(), filter);

        // Assert: the repository's order is kept.
        Assert.Equal((SurveyStatus.Pending, new DateTime(2026, 11, 1), new DateTime(2026, 11, 30)), _surveys.RequestedList);
        Assert.Equal(new[] { 15, 16 }, Assert.Single(_stays.StayRequests));
        Assert.Equal(new[] { 1, 2 }, rows.Select(row => row.Survey.Id));
        Assert.Equal("Trần Minh Đức", rows[0].Stay.CustomerName);
    }

    [Fact]
    public void GetPending_Pending_CountsCalendarDaysSinceCheckOut()
    {
        // Arrange: checked out 18/11 at 23:00, now 20/11 at 09:00: 34 hours, but two days on the calendar.
        // The completed survey waits for nothing.
        PutPending(1, bookingId: 15, new DateTime(2026, 11, 18, 23, 0, 0), "Trần Minh Đức");
        PutPending(2, bookingId: 16, new DateTime(2026, 11, 20, 8, 0, 0), "Nguyễn Thị Lan");
        Put(3, bookingId: 17, SurveyStatus.Completed, new DateTime(2026, 11, 10, 11, 0, 0), "Lê Hoàng Anh");

        // Act
        IReadOnlyList<SurveyRow> rows = Service().GetPending(TicketTestData.An(), new SurveyFilter());

        // Assert
        Assert.Equal(new int?[] { 2, 0, null }, rows.Select(row => row.WaitingDays));
    }

    [Theory]
    [InlineData("đức", new[] { 1 })]
    [InlineData("  NGUYỄN ", new[] { 2 })]
    [InlineData("n", new[] { 1, 2 })]
    [InlineData("Phạm", new int[0])]
    public void GetPending_CustomerName_KeepsNamesContainingItInAnyCase(string typed, int[] expected)
    {
        // Arrange
        PutPending(1, bookingId: 15, new DateTime(2026, 11, 19, 11, 0, 0), "Trần Minh Đức");
        PutPending(2, bookingId: 16, new DateTime(2026, 11, 18, 11, 0, 0), "Nguyễn Thị Lan");

        // Act
        IReadOnlyList<SurveyRow> rows = Service().GetPending(TicketTestData.An(), new SurveyFilter(CustomerName: typed));

        // Assert
        Assert.Equal(expected, rows.Select(row => row.Survey.Id));
    }

    private void PutPending(int id, int bookingId, DateTime checkedOutAt, string customerName)
    {
        Put(id, bookingId, SurveyStatus.Pending, checkedOutAt, customerName);
    }

    private void Put(int id, int bookingId, SurveyStatus status, DateTime checkedOutAt, string customerName)
    {
        bool completed = status == SurveyStatus.Completed;
        _surveys.Listed.Add(SatisfactionSurvey.Restore(
            id, bookingId, status, checkedOutAt,
            completed ? checkedOutAt.AddHours(1) : null, completed ? TicketTestData.AnId : null, "", []));
        _stays.AddStay(new StaySummary(
            bookingId, bookingId, customerName, "305", checkedOutAt.Date.AddDays(-2), checkedOutAt.Date));
    }

    private SurveyService Service()
    {
        return new SurveyService(
            _surveys, new FakeSurveyCriterionRepository(), _stays, new FakeCustomerDirectory(), new FakeEmployeeRepository(),
            new FakeUnitOfWork(), new FixedClock(_now));
    }
}
