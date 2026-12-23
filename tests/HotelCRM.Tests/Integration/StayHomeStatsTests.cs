using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Tests.Fakes;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short check of <see cref="StayService.GetHomeStats"/> (home page, frm001) on <see cref="CustomerReportTestData"/>,
/// whose booking 5 is in house; not one of the four integration cases of PLAN 5.8.
/// </summary>
public class StayHomeStatsTests
{
    [Fact]
    public void GetHomeStats_BeyondOnePage_ListsAllDeparturesAndArrivals()
    {
        using TestDatabase database = CustomerReportTestData.Create();
        Run(database, """
            WITH RECURSIVE numbers(i) AS (VALUES(1) UNION ALL SELECT i+1 FROM numbers WHERE i < 102)
            INSERT INTO bookings (CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status,
                                  CreatedById, CreatedAt, CheckedInAt)
            SELECT 1, 3, '2026-12-05', '2026-12-07', 1500000, 'Reserved', 1, '2026-12-01 08:00:00', NULL FROM numbers
            UNION ALL
            SELECT 1, 4, '2026-12-04', '2026-12-05', 1500000, 'CheckedIn', 1, '2026-12-01 08:00:00',
                   '2026-12-04 14:00:00' FROM numbers;
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var service = new StayService(
            new RoomRepository(unitOfWork),
            new BookingRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            new PointTransactionRepository(unitOfWork),
            new InteractionRepository(unitOfWork),
            new FakeSurveyScheduler(),
            unitOfWork,
            new FixedClock(new DateTime(2026, 12, 5, 9, 0, 0)));

        // Act
        StayHomeStats stats = service.GetHomeStats();

        Assert.Equal(103, stats.InHouseCount);
        Assert.Equal(stats.InHouseCount, stats.InHouse.Count);
        Assert.Equal(102, stats.ArrivingToday.Count);
        Assert.Equal(Enumerable.Range(7, 102), stats.ArrivingToday.Select(row => row.Id));
        Assert.Equal(102, stats.DueOut.Count(row => row.RoomId == 4 && row.Id > 6));
    }

    [Fact]
    public void GetHomeStats_OnTheFifthOfDecember_CountsInHouseAndTodaysArrivals()
    {
        // Arrange: 7 arrives today, 8 should have arrived yesterday, 9 arrives tomorrow, 10 is cancelled.
        using TestDatabase database = CustomerReportTestData.Create();
        Run(database, """
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status,
                                  CreatedById, CreatedAt) VALUES
                (7, 1, 3, '2026-12-05', '2026-12-07', 1500000, 'Reserved', 1, '2026-12-01 08:00:00'),
                (8, 3, 4, '2026-12-04', '2026-12-06', 1500000, 'Reserved', 1, '2026-12-01 08:00:00'),
                (9, 3, 2, '2026-12-06', '2026-12-08', 800000, 'Reserved', 1, '2026-12-01 08:00:00'),
                (10, 2, 2, '2026-12-05', '2026-12-06', 800000, 'Cancelled', 1, '2026-12-01 08:00:00');
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var service = new StayService(
            new RoomRepository(unitOfWork),
            new BookingRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            new PointTransactionRepository(unitOfWork),
            new InteractionRepository(unitOfWork),
            new FakeSurveyScheduler(),
            unitOfWork,
            new FixedClock(new DateTime(2026, 12, 5, 9, 0, 0)));

        // Act
        StayHomeStats stats = service.GetHomeStats();

        // Assert
        Assert.Equal(1, stats.InHouseCount);
        Assert.Equal([5], stats.InHouse.Select(booking => booking.Id));
        Assert.Equal([7], stats.ArrivingToday.Select(booking => booking.Id));
    }

    [Fact]
    public void GetHomeStats_SeedOnTheSixthOfDecember_ListsDueOutEarliestFirst()
    {
        // Arrange: the seed's guests in the house, by hand from seed.sql: 64 (402) leaves 04/12, 59 (302) 05/12,
        // 62 (201) and 63 (401) 06/12, 58 (503) 07/12. On 06/12 the first four are due out; 58 leaves tomorrow.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var service = new StayService(
            new RoomRepository(unitOfWork),
            new BookingRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            new PointTransactionRepository(unitOfWork),
            new InteractionRepository(unitOfWork),
            new FakeSurveyScheduler(),
            unitOfWork,
            new FixedClock(new DateTime(2026, 12, 6, 9, 0, 0)));

        // Act
        StayHomeStats stats = service.GetHomeStats();

        // Assert: by check-out day, then by room (201 before 401).
        Assert.Equal([64, 59, 62, 63], stats.DueOut.Select(booking => booking.Id));
        Assert.Equal(5, stats.InHouseCount);
    }

    private static void Run(TestDatabase database, string sql)
    {
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
