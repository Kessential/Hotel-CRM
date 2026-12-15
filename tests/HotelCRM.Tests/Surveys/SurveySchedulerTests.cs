using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Surveys;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Surveys;

/// <summary>L3, Q5: the pending survey created at check-out.</summary>
public class SurveySchedulerTests
{
    private const int BookingId = 15;

    private static readonly DateTime _checkedOutAt = new(2026, 11, 20, 11, 15, 0);

    [Fact]
    public void ScheduleFor_BookingWithoutSurvey_AddsPendingSurveyAtCheckOutTime()
    {
        // Arrange
        var surveys = new FakeSurveyRepository();
        var scheduler = new SurveyScheduler(surveys);

        // Act
        scheduler.ScheduleFor(BookingId, _checkedOutAt);

        // Assert
        SatisfactionSurvey survey = Assert.Single(surveys.All);
        Assert.Equal(BookingId, survey.BookingId);
        Assert.Equal(SurveyStatus.Pending, survey.Status);
        Assert.Equal(_checkedOutAt, survey.CreatedAt);
    }

    [Fact]
    public void ScheduleFor_BookingAlreadySurveyed_ThrowsAndAddsNothing()
    {
        // Arrange
        var surveys = new FakeSurveyRepository();
        var scheduler = new SurveyScheduler(surveys);
        scheduler.ScheduleFor(BookingId, _checkedOutAt);

        // Act
        var error = Assert.Throws<BusinessRuleException>(() => scheduler.ScheduleFor(BookingId, _checkedOutAt));

        // Assert
        Assert.Equal("Đặt phòng 15 đã có phiếu khảo sát.", error.Message);
        Assert.Single(surveys.All);
    }
}
