namespace HotelCRM.Domain.Surveys;

/// <summary>
/// Reads the survey criteria catalog (<c>survey_criteria</c>). Implemented by the DAL (SurveyCriterionRepository).
/// Read only: the five criteria come from the sample data and no page edits them (<c>06-erd.md</c> section 2.6).
/// </summary>
public interface ISurveyCriterionRepository
{
    /// <summary>The criteria in use (<c>IsActive = 1</c>) in display order: the rows of BM3 and the list Q5 checks against.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<SurveyCriterion> GetActive();
}
