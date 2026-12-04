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
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Creates the service on the request's repositories and unit of work.</summary>
    public SurveyService(
        ISurveyRepository surveys,
        ISurveyCriterionRepository criteria,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _surveys = surveys;
        _criteria = criteria;
        _unitOfWork = unitOfWork;
        _clock = clock;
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
