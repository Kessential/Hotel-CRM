using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Surveys;

namespace HotelCRM.BLL.Services;

/// <summary>
/// L3: creates the pending survey of a stay that has just ended. The stay subsystem (TV2) calls it from its
/// check-out through <see cref="ISurveyScheduler"/>.
/// </summary>
public sealed class SurveyScheduler : ISurveyScheduler
{
    private readonly ISurveyRepository _surveys;

    /// <summary>Creates the scheduler on the request's survey repository.</summary>
    /// <param name="surveys">Must work on the same unit of work as the caller, so the survey joins its transaction.</param>
    public SurveyScheduler(ISurveyRepository surveys)
    {
        _surveys = surveys;
    }

    /// <summary>
    /// 1. looks up whether the booking already has a survey;
    /// 2. lets <see cref="SatisfactionSurvey.EnsureNoSurveyYet"/> refuse a second one (Q5);
    /// 3. saves a Pending survey created at <paramref name="checkedOutAt"/>.
    /// Opens no transaction of its own: it makes a single write, inside the transaction of the check-out,
    /// so an exception here or later in the check-out leaves neither.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">The booking already has a survey.</exception>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read or written.</exception>
    public void ScheduleFor(int bookingId, DateTime checkedOutAt)
    {
        SatisfactionSurvey.EnsureNoSurveyYet(bookingId, _surveys.ExistsForBooking(bookingId));
        _surveys.Add(SatisfactionSurvey.CreatePending(bookingId, checkedOutAt));
    }
}
