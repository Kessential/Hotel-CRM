using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks of <see cref="SurveyScheduler"/> on a temporary database, called the way the check-out calls
/// it: inside the caller's transaction (P3-M5); not one of the four integration cases of PLAN 5.8.
/// </summary>
public class SurveySchedulerIntegrationTests
{
    private const string CountSurveys = "SELECT COUNT(*) FROM surveys WHERE BookingId = 9001 AND Status = 'Pending';";

    private static readonly DateTime CheckedOutAt = new(2026, 11, 12, 11, 0, 0);

    [Fact]
    public void ScheduleFor_CallerTransactionFails_LeavesNoSurvey()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var scheduler = new SurveyScheduler(new SurveyRepository(unitOfWork));

        // Act: a later step of the check-out fails.
        Assert.Throws<BusinessRuleException>(() => unitOfWork.Execute(() =>
        {
            scheduler.ScheduleFor(CustomerCareTestRows.BookingId, CheckedOutAt);
            throw new BusinessRuleException("Bước sau của trả phòng bị lỗi.");
        }));

        // Assert
        Assert.Equal(0, CustomerCareTestRows.Scalar(database, CountSurveys));
    }

    [Fact]
    public void ScheduleFor_SecondCheckOutOfBooking_ThrowsAndKeepsOneSurvey()
    {
        // Arrange
        using var database = new TestDatabase();
        CustomerCareTestRows.InsertCustomerStays(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var scheduler = new SurveyScheduler(new SurveyRepository(unitOfWork));
        unitOfWork.Execute(() => scheduler.ScheduleFor(CustomerCareTestRows.BookingId, CheckedOutAt));

        // Act
        var error = Assert.Throws<BusinessRuleException>(
            () => unitOfWork.Execute(() => scheduler.ScheduleFor(CustomerCareTestRows.BookingId, CheckedOutAt)));

        // Assert
        Assert.Equal("Đặt phòng 9001 đã có phiếu khảo sát.", error.Message);
        Assert.Equal(1, CustomerCareTestRows.Scalar(database, CountSurveys));
    }
}
