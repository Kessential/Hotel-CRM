using HotelCRM.BLL.Queries;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of <see cref="CustomerCareStats"/> on a temporary database (P3-M6); not one of the four
/// integration cases of PLAN 5.8.
/// </summary>
public class CustomerCareStatsTests
{
    [Fact]
    public void GetTicketCounts_MixedCustomers_CountsTicketsAndComplaintsAndLeavesOutCustomersWithoutTickets()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.InsertCustomerTickets(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act: 9003 has a ticket but is not asked about.
        IReadOnlyDictionary<int, TicketCounts> counts = NewStats(unitOfWork).GetTicketCounts([9001, 9002, 9004, 9005]);

        // Assert: 9004 has no ticket and is not in the result.
        Assert.Equal([9001, 9002, 9005], counts.Keys.Order());
        Assert.Equal(new TicketCounts(Total: 2, Complaints: 1), counts[9001]);
        Assert.Equal(new TicketCounts(Total: 2, Complaints: 1), counts[9002]);
        Assert.Equal(new TicketCounts(Total: 1, Complaints: 0), counts[9005]);
    }

    [Fact]
    public void GetSurveyAverages_CompletedAndPendingSurveys_AveragesTheCompletedOnesAsked()
    {
        // Arrange: booking 9001 scores 5, 4, 4, 3, 5 (4.2); 9002 is pending; 9003 scores 4, 3 (3.5);
        // 9004 is completed but not asked about.
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.Run(database, """
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status,
                                  CreatedById, CreatedAt, CheckedInAt, CheckedOutAt)
                VALUES (9003, 9001, 9001, '2026-11-18', '2026-11-19', 1000000, 'CheckedOut',
                        1, '2026-11-01 08:00:00', '2026-11-18 14:00:00', '2026-11-19 11:00:00'),
                       (9004, 9001, 9001, '2026-11-20', '2026-11-21', 1000000, 'CheckedOut',
                        1, '2026-11-01 08:00:00', '2026-11-20 14:00:00', '2026-11-21 11:00:00');
            INSERT INTO surveys (Id, BookingId, Status, CreatedAt, CompletedAt, RecordedById)
                VALUES (9001, 9001, 'Completed', '2026-11-12 11:00:00', '2026-11-13 09:00:00', 1),
                       (9002, 9002, 'Pending', '2026-11-16 11:00:00', NULL, NULL),
                       (9003, 9003, 'Completed', '2026-11-19 11:00:00', '2026-11-20 09:00:00', 1),
                       (9004, 9004, 'Completed', '2026-11-21 11:00:00', '2026-11-22 09:00:00', 1);
            INSERT INTO survey_answers (SurveyId, CriterionId, Score)
                VALUES (9001, 1, 5), (9001, 2, 4), (9001, 3, 4), (9001, 4, 3), (9001, 5, 5),
                       (9003, 1, 4), (9003, 2, 3),
                       (9004, 1, 1);
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyDictionary<int, decimal> averages = NewStats(unitOfWork).GetSurveyAverages([9001, 9002, 9003]);

        // Assert
        Assert.Equal([9001, 9003], averages.Keys.Order());
        Assert.Equal(4.2m, averages[9001]);
        Assert.Equal(3.5m, averages[9003]);
    }

    [Fact]
    public void GetTicketCounts_EmptyList_ReturnsEmptyWithoutQuery()
    {
        // Arrange
        using UnitOfWork unitOfWork = CustomerCareTestRows.NewUnitOfWorkWithoutDatabase();

        // Act
        IReadOnlyDictionary<int, TicketCounts> counts = NewStats(unitOfWork).GetTicketCounts([]);

        // Assert
        Assert.Empty(counts);
    }

    [Fact]
    public void GetSurveyAverages_EmptyList_ReturnsEmptyWithoutQuery()
    {
        // Arrange
        using UnitOfWork unitOfWork = CustomerCareTestRows.NewUnitOfWorkWithoutDatabase();

        // Act
        IReadOnlyDictionary<int, decimal> averages = NewStats(unitOfWork).GetSurveyAverages([]);

        // Assert
        Assert.Empty(averages);
    }

    private static CustomerCareStats NewStats(UnitOfWork unitOfWork)
    {
        return new CustomerCareStats(
            CustomerCareTestRows.NewTicketRepository(unitOfWork), new SurveyRepository(unitOfWork));
    }
}
