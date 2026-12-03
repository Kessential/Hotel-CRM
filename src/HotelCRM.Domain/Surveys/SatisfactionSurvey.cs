using System.Globalization;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Surveys;

/// <summary>
/// The satisfaction survey of one stay (BM3, table <c>surveys</c>); root of its <see cref="SurveyAnswer"/> rows.
/// Created Pending by the system at check-out (L3) and completed once by an employee (Q5). It refers to the
/// stay by <see cref="BookingId"/> only: bookings belong to the other subsystem.
/// </summary>
public sealed class SatisfactionSurvey : IEntity
{
    /// <summary>Lowest score of a criterion.</summary>
    public const int MinScore = 1;

    /// <summary>Highest score of a criterion.</summary>
    public const int MaxScore = 5;

    private readonly List<SurveyAnswer> _answers;

    private SatisfactionSurvey(
        int id,
        int bookingId,
        SurveyStatus status,
        DateTime createdAt,
        DateTime? completedAt,
        int? recordedById,
        string comment,
        IEnumerable<SurveyAnswer> answers)
    {
        Id = id;
        BookingId = bookingId;
        Status = status;
        CreatedAt = createdAt;
        CompletedAt = completedAt;
        RecordedById = recordedById;
        Comment = comment;
        _answers = answers.ToList();
    }

    /// <summary>Survey number given by SQLite; 0 for a survey that has not been saved yet.</summary>
    public int Id { get; }

    /// <summary>Booking (stay) that is surveyed; at most one survey per booking.</summary>
    public int BookingId { get; }

    /// <summary>Pending or Completed.</summary>
    public SurveyStatus Status { get; private set; }

    /// <summary>Time of check-out, when the survey was created.</summary>
    public DateTime CreatedAt { get; }

    /// <summary>Time the answers were recorded; null while Pending.</summary>
    public DateTime? CompletedAt { get; private set; }

    /// <summary>Employee who recorded the answers; null while Pending.</summary>
    public int? RecordedById { get; private set; }

    /// <summary>Other remarks of the guest; empty when none.</summary>
    public string Comment { get; private set; }

    /// <summary>One score per criterion; empty while Pending.</summary>
    public IReadOnlyList<SurveyAnswer> Answers => _answers;

    /// <summary>Q5: mean of the scores, computed when read and never stored; null while there is no score.</summary>
    public decimal? AverageScore =>
        _answers.Count == 0 ? null : (decimal)_answers.Sum(answer => answer.Score) / _answers.Count;

    /// <summary>Q5: a stay has at most one survey. Checked before L3 creates the pending one.</summary>
    /// <param name="bookingId">Booking that is being checked out.</param>
    /// <param name="hasSurvey">Whether the booking already has a survey, as looked up by the caller.</param>
    /// <exception cref="BusinessRuleException">The booking already has a survey.</exception>
    public static void EnsureNoSurveyYet(int bookingId, bool hasSurvey)
    {
        if (hasSurvey)
        {
            throw new BusinessRuleException($"Đặt phòng {bookingId} đã có phiếu khảo sát.");
        }
    }

    /// <summary>L3: the pending survey of a booking that has just been checked out.</summary>
    /// <param name="bookingId">Booking that was checked out.</param>
    /// <param name="createdAt">Check-out time.</param>
    public static SatisfactionSurvey CreatePending(int bookingId, DateTime createdAt)
    {
        return new SatisfactionSurvey(0, bookingId, SurveyStatus.Pending, createdAt, null, null, string.Empty, []);
    }

    /// <summary>Rebuilds a survey from stored data without running the rules again.</summary>
    internal static SatisfactionSurvey Restore(
        int id,
        int bookingId,
        SurveyStatus status,
        DateTime createdAt,
        DateTime? completedAt,
        int? recordedById,
        string comment,
        IEnumerable<SurveyAnswer> answers)
    {
        return new SatisfactionSurvey(id, bookingId, status, createdAt, completedAt, recordedById, comment, answers);
    }

    /// <summary>
    /// Q5: records the answers. Checks everything before changing anything, in this order: the survey is
    /// still Pending; every answer names an active criterion, at most once, with a score from 1 to 5; every
    /// active criterion is scored. Then the survey becomes Completed.
    /// </summary>
    /// <param name="answers">One score per criterion, as entered.</param>
    /// <param name="activeCriteria">Criteria in use now (<c>survey_criteria.IsActive</c>), in display order.</param>
    /// <param name="comment">Other remarks; optional.</param>
    /// <param name="recordedById">Employee who records the answers (the actor).</param>
    /// <param name="now">Time of recording.</param>
    /// <exception cref="BusinessRuleException">The survey is already Completed.</exception>
    /// <exception cref="ValidationException">An answer names an unknown or retired criterion, a criterion is scored twice, a score is outside 1 to 5, or an active criterion is not scored.</exception>
    public void Complete(
        IReadOnlyList<SurveyAnswer> answers,
        IReadOnlyList<SurveyCriterion> activeCriteria,
        string comment,
        int recordedById,
        DateTime now)
    {
        if (Status != SurveyStatus.Pending)
        {
            throw new BusinessRuleException(string.Format(
                CultureInfo.InvariantCulture,
                "Phiếu khảo sát {0} đã được ghi ngày {1:dd/MM/yyyy}, không ghi lại được.",
                Id,
                CompletedAt));
        }

        Dictionary<int, SurveyCriterion> active = activeCriteria
            .Where(criterion => criterion.IsActive)
            .ToDictionary(criterion => criterion.Id);
        HashSet<int> scored = new();
        foreach (SurveyAnswer answer in answers)
        {
            if (!active.TryGetValue(answer.CriterionId, out SurveyCriterion? criterion))
            {
                throw new ValidationException($"Tiêu chí {answer.CriterionId} không còn dùng trong phiếu khảo sát.");
            }

            if (!scored.Add(answer.CriterionId))
            {
                throw new ValidationException($"Tiêu chí \"{criterion.Name}\" được chấm hai lần.");
            }

            if (answer.Score < MinScore || answer.Score > MaxScore)
            {
                throw new ValidationException(
                    $"Điểm tiêu chí \"{criterion.Name}\" phải từ {MinScore} đến {MaxScore}.");
            }
        }

        List<string> missing = activeCriteria
            .Where(criterion => criterion.IsActive && !scored.Contains(criterion.Id))
            .Select(criterion => criterion.Name)
            .ToList();
        if (missing.Count > 0)
        {
            throw new ValidationException($"Chưa chấm điểm tiêu chí: {string.Join(", ", missing)}.");
        }

        _answers.AddRange(answers);
        Status = SurveyStatus.Completed;
        CompletedAt = now;
        RecordedById = recordedById;
        Comment = comment?.Trim() ?? string.Empty;
    }
}
