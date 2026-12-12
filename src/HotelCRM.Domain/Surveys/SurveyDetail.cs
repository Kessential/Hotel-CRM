using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Surveys;

/// <summary>The detail page of one survey (frm105 <c>?id=</c>, <c>09-giao-dien.md</c> 3.7).</summary>
/// <param name="Survey">The survey with its scores.</param>
/// <param name="Stay">Customer, room and booked dates of the stay.</param>
/// <param name="TierName">The customer's tier now, for the badge in the header.</param>
/// <param name="CustomerPhone">The customer's phone: surveys are mostly taken by calling after checkout.</param>
/// <param name="Criteria">The criteria in use now, in display order: the rows to score on a Pending survey.</param>
/// <param name="RecorderName">Name of the employee who recorded the answers; null while Pending.</param>
public sealed record SurveyDetail(
    SatisfactionSurvey Survey,
    StaySummary Stay,
    string TierName,
    string CustomerPhone,
    IReadOnlyList<SurveyCriterion> Criteria,
    string? RecorderName);
