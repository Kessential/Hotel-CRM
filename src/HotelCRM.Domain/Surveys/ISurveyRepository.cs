namespace HotelCRM.Domain.Surveys;

/// <summary>
/// Stores satisfaction surveys (<c>surveys</c>) with their scores (<c>survey_answers</c>, part of the survey,
/// ON DELETE CASCADE): one aggregate, one interface. Implemented by the DAL (SurveyRepository). Every method
/// runs in the transaction of the caller's <see cref="Interfaces.IUnitOfWork.Execute(System.Action)"/> when one is open.
/// </summary>
public interface ISurveyRepository
{
    /// <summary>
    /// Saves a new Pending survey (L3) and returns the number given by SQLite. <paramref name="survey"/> keeps Id 0.
    /// The caller checks <see cref="ExistsForBooking"/> first; the UNIQUE index on <c>BookingId</c> is the last barrier.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database refused the row (the booking already has a survey) or could not be written.</exception>
    int Add(SatisfactionSurvey survey);

    /// <summary>Whether the booking already has a survey (Q5: one survey per stay).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    bool ExistsForBooking(int bookingId);

    /// <summary>Returns the survey with its scores, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    SatisfactionSurvey? FindById(int id);

    /// <summary>
    /// Saves a survey that <see cref="SatisfactionSurvey.Complete"/> has just completed: its status, time,
    /// recorder and comment, and one row per score, all or nothing. Called once per survey: a completed
    /// survey never changes again (Q5), so the scores are only ever inserted.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database refused the rows or could not be written.</exception>
    void SaveCompletion(SatisfactionSurvey survey);

    /// <summary>
    /// frm001: the satisfaction figures, in one query. The average and its count cover the surveys completed
    /// at or after <paramref name="completedSince"/>; the pending count covers every pending survey.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    SurveyHomeStats GetHomeStats(DateTime completedSince);

    /// <summary>
    /// L6: the average score (Q5, as <see cref="SatisfactionSurvey.AverageScore"/>) of the completed survey of
    /// each of the given bookings. A booking without a completed survey is left out. One query; none for an
    /// empty list.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyDictionary<int, decimal> GetAverageScoresByBooking(IReadOnlyCollection<int> bookingIds);

    /// <summary>
    /// frm105: the surveys with their scores, latest check-out first. One query. The dates are compared with
    /// <see cref="SatisfactionSurvey.CreatedAt"/>, the time of check-out.
    /// </summary>
    /// <param name="status">Pending or Completed, or null for both.</param>
    /// <param name="from">First check-out date, the whole day included; null for no lower bound.</param>
    /// <param name="to">Last check-out date, the whole day included; null for no upper bound.</param>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<SatisfactionSurvey> GetList(SurveyStatus? status, DateTime? from, DateTime? to);
}
