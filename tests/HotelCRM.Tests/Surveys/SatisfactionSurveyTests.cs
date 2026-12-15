using HotelCRM.Domain.Common;
using HotelCRM.Domain.Surveys;

namespace HotelCRM.Tests.Surveys;

/// <summary>Q5: recording a satisfaction survey (TC1-09).</summary>
public class SatisfactionSurveyTests
{
    private const int SurveyId = 7;
    private const int RecorderId = 4;

    private static readonly DateTime _now = new(2026, 11, 20, 9, 0, 0);

    /// <summary>The five criteria in use, ids 1 to 5, in BM3 order.</summary>
    private static readonly IReadOnlyList<SurveyCriterion> _active =
    [
        new SurveyCriterion(1, "Sạch sẽ", isActive: true),
        new SurveyCriterion(2, "Thái độ phục vụ", isActive: true),
        new SurveyCriterion(3, "Tiện nghi phòng", isActive: true),
        new SurveyCriterion(4, "Ăn uống", isActive: true),
        new SurveyCriterion(5, "Giá trị so với giá tiền", isActive: true),
    ];

    [Fact]
    [Trait("TC", "TC1-09")]
    public void Complete_AllFiveScored_CompletesWithAverageFromHandTable()
    {
        // Arrange
        SatisfactionSurvey survey = PendingSurvey();
        SurveyAnswer[] answers = Scores(5, 4, 4, 3, 5);

        // Act
        survey.Complete(answers, _active, "Phòng đẹp", RecorderId, _now);

        // Assert: (5 + 4 + 4 + 3 + 5) / 5 = 4.2.
        Assert.Equal(SurveyStatus.Completed, survey.Status);
        Assert.Equal(_now, survey.CompletedAt);
        Assert.Equal(RecorderId, survey.RecordedById);
        Assert.Equal(5, survey.Answers.Count);
        Assert.Equal(4.2m, survey.AverageScore);
    }

    [Theory]
    [Trait("TC", "TC1-09")]
    [InlineData(1)]
    [InlineData(5)]
    public void Complete_ScoreOnBoundary_Completes(int cleanliness)
    {
        // Arrange
        SatisfactionSurvey survey = PendingSurvey();

        // Act
        survey.Complete(Scores(cleanliness, 3, 3, 3, 3), _active, "", RecorderId, _now);

        // Assert
        Assert.Equal(SurveyStatus.Completed, survey.Status);
    }

    [Theory]
    [Trait("TC", "TC1-09")]
    [InlineData(0)]
    [InlineData(6)]
    public void Complete_ScoreJustOutside1To5_ThrowsValidationAndStaysPending(int cleanliness)
    {
        // Arrange
        SatisfactionSurvey survey = PendingSurvey();

        // Act
        ValidationException error = Assert.Throws<ValidationException>(
            () => survey.Complete(Scores(cleanliness, 3, 3, 3, 3), _active, "", RecorderId, _now));

        // Assert
        Assert.Equal("Điểm tiêu chí \"Sạch sẽ\" phải từ 1 đến 5.", error.Message);
        AssertStillPending(survey);
    }

    [Fact]
    [Trait("TC", "TC1-09")]
    public void Complete_OneActiveCriterionMissing_ThrowsValidationAndStaysPending()
    {
        // Arrange: "Ăn uống" (id 4) is not scored.
        SatisfactionSurvey survey = PendingSurvey();
        SurveyAnswer[] answers = [new(1, 5), new(2, 4), new(3, 4), new(5, 5)];

        // Act
        ValidationException error = Assert.Throws<ValidationException>(
            () => survey.Complete(answers, _active, "", RecorderId, _now));

        // Assert
        Assert.Equal("Chưa chấm điểm tiêu chí: Ăn uống.", error.Message);
        AssertStillPending(survey);
    }

    [Fact]
    [Trait("TC", "TC1-09")]
    public void Complete_RetiredCriterionScored_ThrowsValidationAndStaysPending()
    {
        // Arrange: criterion 9 is retired, so it is not in the active list.
        SatisfactionSurvey survey = PendingSurvey();
        SurveyAnswer[] answers = [.. Scores(5, 4, 4, 3, 5), new(9, 4)];

        // Act
        ValidationException error = Assert.Throws<ValidationException>(
            () => survey.Complete(answers, _active, "", RecorderId, _now));

        // Assert
        Assert.Equal("Tiêu chí 9 không còn dùng trong phiếu khảo sát.", error.Message);
        AssertStillPending(survey);
    }

    [Fact]
    [Trait("TC", "TC1-09")]
    public void Complete_CriterionScoredTwice_ThrowsValidationAndStaysPending()
    {
        // Arrange: "Sạch sẽ" sent twice (a request sent by hand).
        SatisfactionSurvey survey = PendingSurvey();
        SurveyAnswer[] answers = [.. Scores(5, 4, 4, 3, 5), new(1, 2)];

        // Act
        ValidationException error = Assert.Throws<ValidationException>(
            () => survey.Complete(answers, _active, "", RecorderId, _now));

        // Assert
        Assert.Equal("Tiêu chí \"Sạch sẽ\" được chấm hai lần.", error.Message);
        AssertStillPending(survey);
    }

    [Fact]
    [Trait("TC", "TC1-09")]
    public void Complete_AlreadyCompleted_ThrowsBusinessRuleAndKeepsAnswers()
    {
        // Arrange: survey 7 was recorded on 20/11/2026.
        SatisfactionSurvey survey = SatisfactionSurvey.Restore(
            SurveyId, bookingId: 15, SurveyStatus.Completed, _now.AddDays(-1), _now, RecorderId, "", Scores(5, 4, 4, 3, 5));

        // Act
        BusinessRuleException error = Assert.Throws<BusinessRuleException>(
            () => survey.Complete(Scores(1, 1, 1, 1, 1), _active, "", RecorderId, _now.AddDays(1)));

        // Assert
        Assert.Equal("Phiếu khảo sát 7 đã được ghi ngày 20/11/2026, không ghi lại được.", error.Message);
        Assert.Equal(4.2m, survey.AverageScore);
        Assert.Equal(_now, survey.CompletedAt);
    }

    /// <summary>Pending survey 7 of booking 15, created at check-out the day before.</summary>
    private static SatisfactionSurvey PendingSurvey()
    {
        return SatisfactionSurvey.Restore(
            SurveyId, bookingId: 15, SurveyStatus.Pending, _now.AddDays(-1), null, null, "", []);
    }

    /// <summary>Scores of criteria 1 to 5, in order.</summary>
    private static SurveyAnswer[] Scores(int c1, int c2, int c3, int c4, int c5)
    {
        return [new(1, c1), new(2, c2), new(3, c3), new(4, c4), new(5, c5)];
    }

    private static void AssertStillPending(SatisfactionSurvey survey)
    {
        Assert.Equal(SurveyStatus.Pending, survey.Status);
        Assert.Empty(survey.Answers);
        Assert.Null(survey.CompletedAt);
    }
}
