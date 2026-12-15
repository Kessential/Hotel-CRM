namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// Boundary interface: lets the stay subsystem (TV2) ask the survey subsystem (TV1) for a satisfaction
/// survey when a guest checks out. Declared by TV2, implemented by TV1 (<c>SurveyScheduler</c>);
/// tests use <c>FakeSurveyScheduler</c>. Signature agreed 29/11 (07-thiet-ke-lop.md, section 6.3).
/// </summary>
public interface ISurveyScheduler
{
    /// <summary>
    /// L3: creates the pending survey of a booking that has just been checked out. Runs inside the caller's
    /// transaction; an exception makes the caller roll back the check-out.
    /// </summary>
    /// <param name="bookingId">The booking that has just been checked out.</param>
    /// <param name="checkedOutAt">Check-out time, from the caller's clock.</param>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">The booking already has a survey.</exception>
    void ScheduleFor(int bookingId, DateTime checkedOutAt);
}
