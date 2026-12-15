using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Surveys;

/// <summary>One row of the survey list of frm105.</summary>
/// <param name="Survey">
/// The survey with its scores. <see cref="SatisfactionSurvey.CreatedAt"/> is the check-out date the list shows:
/// the survey is created when the guest actually leaves (L3), while the dates of <paramref name="Stay"/> are the
/// booked ones.
/// </param>
/// <param name="Stay">Customer, room and booked dates of the stay.</param>
/// <param name="WaitingDays">Calendar days since check-out for a Pending survey; null for a Completed one.</param>
public sealed record SurveyRow(SatisfactionSurvey Survey, StaySummary Stay, int? WaitingDays);
