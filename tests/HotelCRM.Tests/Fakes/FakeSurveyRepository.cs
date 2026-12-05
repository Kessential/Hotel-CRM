using HotelCRM.Domain.Surveys;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Surveys kept in memory for the tests of the survey services. Like the real repository, <see cref="Add"/>
/// leaves the given object at Id 0 and keeps a copy under the new number.
/// </summary>
internal sealed class FakeSurveyRepository : ISurveyRepository
{
    private readonly Dictionary<int, SatisfactionSurvey> _surveys = new();
    private readonly List<SatisfactionSurvey> _savedCompletions = new();

    /// <summary>Every survey held, whether put by the test or added by the code under test.</summary>
    public IReadOnlyCollection<SatisfactionSurvey> All => _surveys.Values;

    /// <summary>The surveys passed to <see cref="SaveCompletion"/>, in order.</summary>
    public IReadOnlyList<SatisfactionSurvey> SavedCompletions => _savedCompletions;

    /// <summary>What <see cref="GetHomeStats"/> returns.</summary>
    public SurveyHomeStats HomeStats { get; set; } = new(null, 0, 0);

    /// <summary>The start of the period of the last <see cref="GetHomeStats"/> call.</summary>
    public DateTime? RequestedSince { get; private set; }

    /// <summary>What <see cref="GetList"/> returns.</summary>
    public List<SatisfactionSurvey> Listed { get; } = new();

    /// <summary>The arguments of the last <see cref="GetList"/> call.</summary>
    public (SurveyStatus? Status, DateTime? From, DateTime? To)? RequestedList { get; private set; }

    /// <summary>Stores a survey that already has its number.</summary>
    public void Put(SatisfactionSurvey survey)
    {
        _surveys.Add(survey.Id, survey);
    }

    public int Add(SatisfactionSurvey survey)
    {
        int id = _surveys.Count == 0 ? 1 : _surveys.Keys.Max() + 1;
        _surveys.Add(id, SatisfactionSurvey.Restore(
            id, survey.BookingId, survey.Status, survey.CreatedAt, survey.CompletedAt, survey.RecordedById,
            survey.Comment, survey.Answers));
        return id;
    }

    public bool ExistsForBooking(int bookingId)
    {
        return _surveys.Values.Any(survey => survey.BookingId == bookingId);
    }

    public SatisfactionSurvey? FindById(int id)
    {
        return _surveys.GetValueOrDefault(id);
    }

    public void SaveCompletion(SatisfactionSurvey survey)
    {
        _savedCompletions.Add(survey);
    }

    public SurveyHomeStats GetHomeStats(DateTime completedSince)
    {
        RequestedSince = completedSince;
        return HomeStats;
    }

    public IReadOnlyDictionary<int, decimal> GetAverageScoresByBooking(IReadOnlyCollection<int> bookingIds)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<SatisfactionSurvey> GetList(SurveyStatus? status, DateTime? from, DateTime? to)
    {
        RequestedList = (status, from, to);
        return Listed;
    }
}
