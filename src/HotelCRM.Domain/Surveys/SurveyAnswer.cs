namespace HotelCRM.Domain.Surveys;

/// <summary>
/// The score given to one criterion of a survey (one row of <c>survey_answers</c>). It does not check the
/// score itself: the error message must name the criterion, which only
/// <see cref="SatisfactionSurvey.Complete"/> knows (Q5).
/// </summary>
/// <param name="CriterionId">Id of the criterion.</param>
/// <param name="Score">Score; valid from 1 to 5.</param>
public sealed record SurveyAnswer(int CriterionId, int Score);
