using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Surveys;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC05: records satisfaction surveys (frm105) and gives the survey figures of the home page (frm001).
/// Every role may do both (<c>04-quy-tac.md</c> section 1.2), so <c>Employee</c> has no permission question
/// for them and nothing is checked here; the pages still require a login.
/// </summary>
public sealed class SurveyService
{
    // "The last 30 days" of the satisfaction tile on frm001 (09-giao-dien.md 2.2).
    private const int HomeStatsDays = 30;

    private readonly ISurveyRepository _surveys;
    private readonly ISurveyCriterionRepository _criteria;
    private readonly IStayLookup _stays;
    private readonly ICustomerDirectory _customers;
    private readonly IEmployeeRepository _employees;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Creates the service on the request's repositories and unit of work.</summary>
    public SurveyService(
        ISurveyRepository surveys,
        ISurveyCriterionRepository criteria,
        IStayLookup stays,
        ICustomerDirectory customers,
        IEmployeeRepository employees,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _surveys = surveys;
        _criteria = criteria;
        _stays = stays;
        _customers = customers;
        _employees = employees;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>
    /// frm105: the survey list, latest check-out first, with Pending surveys only or both kinds as the filter
    /// says.
    /// 1. reads the surveys of the chosen status and check-out dates;
    /// 2. asks the stay subsystem once for the customer, room and booked dates of all of them;
    /// 3. keeps those whose customer name contains the text typed, accents and case ignored. The name is filtered here
    ///    because it belongs to the other subsystem (07 section 6.1).
    /// </summary>
    /// <param name="actor">The logged-in employee; every role sees the list.</param>
    /// <param name="filter">Values of the filter bar.</param>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<SurveyRow> GetPending(Employee actor, SurveyFilter filter)
    {
        IReadOnlyList<SatisfactionSurvey> surveys = _surveys.GetList(filter.Status, filter.From, filter.To);
        // Every booking exists: surveys.BookingId is a foreign key.
        IReadOnlyDictionary<int, StaySummary> stays =
            _stays.GetStays(surveys.Select(survey => survey.BookingId).ToList());
        DateTime today = _clock.Now.Date;
        string name = SearchText.Fold(filter.CustomerName?.Trim() ?? string.Empty);

        return surveys
            .Select(survey => new SurveyRow(
                survey,
                stays[survey.BookingId],
                survey.Status == SurveyStatus.Pending ? (today - survey.CreatedAt.Date).Days : null))
            // Every name contains the empty text.
            .Where(row => SearchText.Fold(row.Stay.CustomerName).Contains(name, StringComparison.Ordinal))
            .ToList();
    }

    /// <summary>
    /// frm105 <c>?id=</c>: one survey with what its detail page shows.
    /// 1. reads the survey with its scores;
    /// 2. asks the stay subsystem for the customer, room and booked dates, then the customer subsystem for the tier;
    /// 3. reads the criteria in use now and, for a completed survey, the name of the employee who recorded it.
    /// </summary>
    /// <param name="actor">The logged-in employee; every role may open a survey.</param>
    /// <param name="surveyId">Number of the survey.</param>
    /// <exception cref="BusinessRuleException">There is no such survey.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public SurveyDetail GetDetail(Employee actor, int surveyId)
    {
        SatisfactionSurvey survey = _surveys.FindById(surveyId)
            ?? throw new BusinessRuleException($"Không tìm thấy phiếu khảo sát {surveyId}.");
        // The booking exists: surveys.BookingId is a foreign key.
        StaySummary stay = _stays.GetStays([survey.BookingId])[survey.BookingId];
        CustomerSummary customer = _customers.GetSummary(stay.CustomerId);
        string? recorder = survey.RecordedById is { } recorderId
            ? _employees.GetFullNames([recorderId]).GetValueOrDefault(recorderId)
            : null;
        return new SurveyDetail(survey, stay, customer.TierName, customer.Phone, _criteria.GetActive(), recorder);
    }

    /// <summary>frm105: the criteria a survey must score now, in display order (BM3).</summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<SurveyCriterion> GetCriteria()
    {
        return _criteria.GetActive();
    }

    /// <summary>
    /// frm001: average score of the surveys completed in the last 30 days (up to this time of day), how many
    /// they are, and how many surveys are still pending.
    /// </summary>
    /// <param name="actor">The logged-in employee; every role sees these figures.</param>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public SurveyHomeStats GetHomeStats(Employee actor)
    {
        return _surveys.GetHomeStats(_clock.Now.AddDays(-HomeStatsDays));
    }

    /// <summary>
    /// UC05, Q5: records the answers of a pending survey. In one transaction:
    /// 1. loads the survey again;
    /// 2. loads the criteria in use now;
    /// 3. lets <see cref="SatisfactionSurvey.Complete"/> check everything and complete the survey, recorded by
    ///    <paramref name="actor"/> at the time of the clock;
    /// 4. saves the survey and its scores.
    /// Loading inside the transaction stops two people from recording the same survey: the second one
    /// finds it already Completed.
    /// </summary>
    /// <param name="actor">The logged-in employee, stored as the recorder.</param>
    /// <param name="surveyId">Number of the survey.</param>
    /// <param name="answers">One score per criterion, as entered.</param>
    /// <param name="comment">Other remarks; optional.</param>
    /// <exception cref="BusinessRuleException">The survey does not exist or is already Completed.</exception>
    /// <exception cref="ValidationException">The answers break Q5.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void Complete(Employee actor, int surveyId, IReadOnlyList<SurveyAnswer> answers, string comment)
    {
        _unitOfWork.Execute(() =>
        {
            SatisfactionSurvey survey = _surveys.FindById(surveyId)
                ?? throw new BusinessRuleException($"Không tìm thấy phiếu khảo sát {surveyId}.");
            survey.Complete(answers, _criteria.GetActive(), comment, actor.Id, _clock.Now);
            _surveys.SaveCompletion(survey);
        });
    }
}
