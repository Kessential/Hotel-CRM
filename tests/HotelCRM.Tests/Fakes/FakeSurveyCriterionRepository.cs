using HotelCRM.Domain.Surveys;

namespace HotelCRM.Tests.Fakes;

/// <summary>The survey criteria a test declares; returns the ones in use, as the real repository does.</summary>
internal sealed class FakeSurveyCriterionRepository : ISurveyCriterionRepository
{
    private readonly IReadOnlyList<SurveyCriterion> _criteria;

    public FakeSurveyCriterionRepository(params SurveyCriterion[] criteria)
    {
        _criteria = criteria;
    }

    public IReadOnlyList<SurveyCriterion> GetActive()
    {
        return _criteria.Where(criterion => criterion.IsActive).ToList();
    }
}
