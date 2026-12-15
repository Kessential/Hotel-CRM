namespace HotelCRM.Domain.Surveys;

/// <summary>The satisfaction figures of the home page (frm001, <c>09-giao-dien.md</c> section 2.2).</summary>
/// <param name="AverageScore">Mean of the average scores of the surveys completed in the period; null when there is none.</param>
/// <param name="SurveyCount">Number of surveys that average comes from.</param>
/// <param name="PendingCount">Number of surveys still waiting to be recorded, of any date.</param>
public sealed record SurveyHomeStats(decimal? AverageScore, int SurveyCount, int PendingCount);
