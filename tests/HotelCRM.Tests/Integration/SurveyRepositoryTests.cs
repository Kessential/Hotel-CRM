using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Surveys;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of <see cref="SurveyRepository"/> on a temporary database (P3-M3);
/// not one of the four integration cases of PLAN 5.8.
/// </summary>
public class SurveyRepositoryTests
{
    private static readonly DateTime CheckedOutAt = new(2026, 11, 12, 11, 0, 0);

    [Fact]
    public void Add_PendingSurvey_SavesItForTheBooking()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new SurveyRepository(unitOfWork);

        // Act
        int id = repository.Add(SatisfactionSurvey.CreatePending(CustomerCareTestRows.BookingId, CheckedOutAt));
        SatisfactionSurvey? saved = repository.FindById(id);

        // Assert
        Assert.True(repository.ExistsForBooking(CustomerCareTestRows.BookingId));
        Assert.False(repository.ExistsForBooking(CustomerCareTestRows.SecondBookingId));
        Assert.NotNull(saved);
        Assert.Equal(SurveyStatus.Pending, saved.Status);
        Assert.Equal(CheckedOutAt, saved.CreatedAt);
        Assert.Empty(saved.Answers);
    }

    [Fact]
    public void Add_SecondSurveyForBooking_ThrowsDataAccessException()
    {
        // Arrange: the UNIQUE index on surveys.BookingId is the last barrier of Q5 (one survey per stay).
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new SurveyRepository(unitOfWork);
        repository.Add(SatisfactionSurvey.CreatePending(CustomerCareTestRows.BookingId, CheckedOutAt));

        // Act and assert
        Assert.Throws<DataAccessException>(
            () => repository.Add(SatisfactionSurvey.CreatePending(CustomerCareTestRows.BookingId, CheckedOutAt)));
    }

    [Fact]
    public void SaveCompletion_CompletedSurvey_SavesStatusAndScores()
    {
        // Arrange: scores 5, 4, 4, 3, 5 on the five seeded criteria; hand average 21 / 5 = 4.2.
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var repository = new SurveyRepository(unitOfWork);
        var criteria = new SurveyCriterionRepository(unitOfWork);
        int id = repository.Add(SatisfactionSurvey.CreatePending(CustomerCareTestRows.BookingId, CheckedOutAt));
        DateTime recordedAt = new(2026, 11, 13, 9, 30, 0);
        SurveyAnswer[] answers = [new(1, 5), new(2, 4), new(3, 4), new(4, 3), new(5, 5)];

        // Act
        unitOfWork.Execute(() =>
        {
            SatisfactionSurvey survey = repository.FindById(id)!;
            survey.Complete(answers, criteria.GetActive(), "Phòng sạch, nhân viên thân thiện.", TicketTestData.AnId, recordedAt);
            repository.SaveCompletion(survey);
        });
        SatisfactionSurvey? saved = repository.FindById(id);

        // Assert
        Assert.Equal(SurveyStatus.Completed, saved!.Status);
        Assert.Equal(recordedAt, saved.CompletedAt);
        Assert.Equal(TicketTestData.AnId, saved.RecordedById);
        Assert.Equal(answers, saved.Answers);
        Assert.Equal(4.2m, saved.AverageScore);
    }
}
