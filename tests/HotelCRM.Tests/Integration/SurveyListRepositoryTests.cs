using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Surveys;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks, on a temporary database, of the survey list query of frm105 in
/// <see cref="SurveyRepository"/>; not one of the four integration cases of PLAN 5.8.
/// Surveys: 9001 Completed (checked out 12/11 11:00, scores 5 and 4), 9002 Pending (16/11 11:00),
/// 9003 Completed (14/11 23:59, score 2).
/// </summary>
public class SurveyListRepositoryTests
{
    public static TheoryData<SurveyStatus?, DateTime?, DateTime?, int[]> Filters() => new()
    {
        { null, null, null, [9002, 9003, 9001] },
        { SurveyStatus.Pending, null, null, [9002] },
        { SurveyStatus.Completed, null, null, [9003, 9001] },
        { null, new DateTime(2026, 11, 12), new DateTime(2026, 11, 14), [9003, 9001] },
        { null, new DateTime(2026, 11, 13), null, [9002, 9003] },
        { SurveyStatus.Pending, null, new DateTime(2026, 11, 15), [] },
    };

    [Theory]
    [MemberData(nameof(Filters))]
    public void GetList_Filter_ReturnsLatestCheckOutFirst(SurveyStatus? status, DateTime? from, DateTime? to, int[] expected)
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<SatisfactionSurvey> surveys = new SurveyRepository(unitOfWork).GetList(status, from, to);

        // Assert
        Assert.Equal(expected, surveys.Select(survey => survey.Id));
    }

    [Fact]
    public void GetList_Surveys_CarryTheirOwnScores()
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<SatisfactionSurvey> surveys = new SurveyRepository(unitOfWork).GetList(null, null, null);

        // Assert: by hand, 9002 has no score, 9003 averages 2, 9001 averages (5 + 4) / 2 = 4.5.
        Assert.Equal(new decimal?[] { null, 2m, 4.5m }, surveys.Select(survey => survey.AverageScore));
        Assert.Equal(new[] { new SurveyAnswer(1, 5), new SurveyAnswer(2, 4) }, surveys[2].Answers);
    }

    private static TestDatabase NewDatabase()
    {
        var database = new TestDatabase();
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status,
                                  CreatedById, CreatedAt, CheckedInAt, CheckedOutAt)
            VALUES (9003, 9001, 9001, '2026-11-13', '2026-11-14', 1000000, 'CheckedOut',
                    1, '2026-11-01 08:00:00', '2026-11-13 14:00:00', '2026-11-14 23:59:00');
            INSERT INTO surveys (Id, BookingId, Status, CreatedAt, CompletedAt, RecordedById)
            VALUES (9001, 9001, 'Completed', '2026-11-12 11:00:00', '2026-11-13 09:00:00', 1),
                   (9002, 9002, 'Pending',   '2026-11-16 11:00:00', NULL, NULL),
                   (9003, 9003, 'Completed', '2026-11-14 23:59:00', '2026-11-15 09:00:00', 1);
            INSERT INTO survey_answers (SurveyId, CriterionId, Score)
            VALUES (9001, 2, 4), (9003, 3, 2), (9001, 1, 5);
            """);
        return database;
    }
}
