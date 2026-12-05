using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Surveys;
using HotelCRM.Tests.Fakes;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Surveys;

/// <summary>UC05: what <see cref="SurveyService"/> looks up, passes to the Domain and saves.</summary>
public class SurveyServiceTests
{
    private const int SurveyId = 7;

    private static readonly DateTime _now = new(2026, 11, 20, 9, 0, 0);

    private readonly FakeSurveyRepository _surveys = new();

    [Fact]
    public void Complete_PendingSurvey_SavesScoresWithRecorderAndClockTime()
    {
        // Arrange
        PutPendingSurvey();

        // Act
        Service().Complete(TicketTestData.An(), SurveyId, Scores(5, 4, 4, 3, 5), "Phòng đẹp");

        // Assert: (5 + 4 + 4 + 3 + 5) / 5 = 4.2.
        SatisfactionSurvey saved = Assert.Single(_surveys.SavedCompletions);
        Assert.Equal(SurveyId, saved.Id);
        Assert.Equal(SurveyStatus.Completed, saved.Status);
        Assert.Equal(_now, saved.CompletedAt);
        Assert.Equal(TicketTestData.AnId, saved.RecordedById);
        Assert.Equal("Phòng đẹp", saved.Comment);
        Assert.Equal(4.2m, saved.AverageScore);
    }

    [Fact]
    public void Complete_UnknownSurvey_ThrowsBusinessRule()
    {
        // Act
        var error = Assert.Throws<BusinessRuleException>(
            () => Service().Complete(TicketTestData.An(), 99, Scores(5, 4, 4, 3, 5), ""));

        // Assert
        Assert.Equal("Không tìm thấy phiếu khảo sát 99.", error.Message);
        Assert.Empty(_surveys.SavedCompletions);
    }

    [Fact]
    public void Complete_CriterionInUseNotScored_ThrowsAndSavesNothing()
    {
        // Arrange: four scores, "Ăn uống" (criterion 4) left out.
        PutPendingSurvey();
        SurveyAnswer[] answers = [new(1, 5), new(2, 4), new(3, 4), new(5, 5)];

        // Act
        var error = Assert.Throws<ValidationException>(
            () => Service().Complete(TicketTestData.An(), SurveyId, answers, ""));

        // Assert
        Assert.Equal("Chưa chấm điểm tiêu chí: Ăn uống.", error.Message);
        Assert.Empty(_surveys.SavedCompletions);
    }

    [Fact]
    public void GetHomeStats_Always_AsksForTheLast30Days()
    {
        // Arrange
        _surveys.HomeStats = new SurveyHomeStats(4.1m, 5, 3);

        // Act
        SurveyHomeStats stats = Service().GetHomeStats(TicketTestData.An());

        // Assert: 30 days before 20/11/2026 09:00 is 21/10/2026 09:00.
        Assert.Equal(new DateTime(2026, 10, 21, 9, 0, 0), _surveys.RequestedSince);
        Assert.Equal(new SurveyHomeStats(4.1m, 5, 3), stats);
    }

    // The one place that builds the service, with the five criteria in use in BM3 order.
    private SurveyService Service()
    {
        var criteria = new FakeSurveyCriterionRepository(
            new SurveyCriterion(1, "Sạch sẽ", isActive: true),
            new SurveyCriterion(2, "Thái độ phục vụ", isActive: true),
            new SurveyCriterion(3, "Tiện nghi phòng", isActive: true),
            new SurveyCriterion(4, "Ăn uống", isActive: true),
            new SurveyCriterion(5, "Giá trị so với giá tiền", isActive: true));
        return new SurveyService(
            _surveys, criteria, new FakeStayLookup(), new FakeCustomerDirectory(), new FakeEmployeeRepository(),
            new FakeUnitOfWork(), new FixedClock(_now));
    }

    private void PutPendingSurvey()
    {
        _surveys.Put(SatisfactionSurvey.Restore(
            SurveyId, 15, SurveyStatus.Pending, new DateTime(2026, 11, 19, 11, 0, 0), null, null, "", []));
    }

    private static SurveyAnswer[] Scores(params int[] scores)
    {
        return scores.Select((score, index) => new SurveyAnswer(index + 1, score)).ToArray();
    }
}
