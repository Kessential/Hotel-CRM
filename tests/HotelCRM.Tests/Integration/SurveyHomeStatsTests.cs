using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Surveys;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// The query behind the satisfaction figures of frm001 (<see cref="SurveyRepository.GetHomeStats"/>, P3-M5);
/// not one of the four integration cases of PLAN 5.8. Surveys of the seed are removed first, so the
/// expected figures only depend on the rows written here.
/// </summary>
public class SurveyHomeStatsTests
{
    private static readonly DateTime Since = new(2026, 10, 21, 9, 0, 0);

    [Fact]
    public void GetHomeStats_SurveysInAndBeforeThePeriod_AveragesTheSurveysOfThePeriod()
    {
        // Arrange: 9001 scores 5, 4, 4, 3, 5 (average 4.2); 9002, completed exactly at the start of the period,
        // scores 3, 3 on two criteria (3.0); 9003, completed one second earlier, scores 1; 9004 is pending.
        using var database = NewDatabaseWithoutSurveys();
        CustomerCareTestRows.Run(database, """
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status,
                                  CreatedById, CreatedAt, CheckedInAt, CheckedOutAt)
                VALUES (9003, 9001, 9001, '2026-10-18', '2026-10-19', 1000000, 'CheckedOut',
                        1, '2026-10-01 08:00:00', '2026-10-18 14:00:00', '2026-10-19 11:00:00'),
                       (9004, 9001, 9001, '2026-11-18', '2026-11-19', 1000000, 'CheckedOut',
                        1, '2026-11-01 08:00:00', '2026-11-18 14:00:00', '2026-11-19 11:00:00');
            INSERT INTO surveys (Id, BookingId, Status, CreatedAt, CompletedAt, RecordedById)
                VALUES (9001, 9001, 'Completed', '2026-11-12 11:00:00', '2026-11-13 09:30:00', 1),
                       (9002, 9002, 'Completed', '2026-10-20 11:00:00', '2026-10-21 09:00:00', 1),
                       (9003, 9003, 'Completed', '2026-10-19 11:00:00', '2026-10-21 08:59:59', 1),
                       (9004, 9004, 'Pending', '2026-11-19 11:00:00', NULL, NULL);
            INSERT INTO survey_answers (SurveyId, CriterionId, Score)
                VALUES (9001, 1, 5), (9001, 2, 4), (9001, 3, 4), (9001, 4, 3), (9001, 5, 5),
                       (9002, 1, 3), (9002, 2, 3),
                       (9003, 1, 1), (9003, 2, 1);
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        SurveyHomeStats stats = new SurveyRepository(unitOfWork).GetHomeStats(Since);

        // Assert: (4.2 + 3.0) / 2 = 3.6, the mean per survey (the mean of the seven answers would be 3.86).
        Assert.Equal(new SurveyHomeStats(3.6m, 2, 1), stats);
    }

    [Fact]
    public void GetHomeStats_NoSurvey_HasNoAverage()
    {
        // Arrange
        using var database = NewDatabaseWithoutSurveys();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        SurveyHomeStats stats = new SurveyRepository(unitOfWork).GetHomeStats(Since);

        // Assert
        Assert.Equal(new SurveyHomeStats(null, 0, 0), stats);
    }

    private static TestDatabase NewDatabaseWithoutSurveys()
    {
        var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, "DELETE FROM surveys;");
        return database;
    }
}
