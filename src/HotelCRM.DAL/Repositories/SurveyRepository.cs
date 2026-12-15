using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Surveys;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>Stores satisfaction surveys in <c>surveys</c> and their scores in <c>survey_answers</c>.</summary>
public sealed class SurveyRepository : ISurveyRepository
{
    private const string InsertSurvey = """
        INSERT INTO surveys (BookingId, Status, CreatedAt, CompletedAt, RecordedById, Comment)
        VALUES ($bookingId, $status, $createdAt, $completedAt, $recordedById, $comment)
        RETURNING Id;
        """;

    // Surveys and their scores in one query: one row per score, or one row with NULL score columns
    // for a Pending survey (LEFT JOIN).
    private const string SelectSurveys = """
        SELECT s.Id, s.BookingId, s.Status, s.CreatedAt, s.CompletedAt, s.RecordedById, s.Comment,
               a.CriterionId, a.Score
        FROM surveys s
        LEFT JOIN survey_answers a ON a.SurveyId = s.Id
        """;

    private const string SelectById = SelectSurveys + " WHERE s.Id = $id ORDER BY a.CriterionId;";

    // frm105. The rows of one survey stay together because the order ends with its number before the criterion.
    private const string SelectList = SelectSurveys + """
         WHERE ($status IS NULL OR s.Status = $status)
           AND ($from IS NULL OR s.CreatedAt >= $from)
           AND ($to IS NULL OR s.CreatedAt <= $to)
         ORDER BY s.CreatedAt DESC, s.Id DESC, a.CriterionId;
        """;

    private const string UpdateCompletion = """
        UPDATE surveys
        SET Status = $status, CompletedAt = $completedAt, RecordedById = $recordedById, Comment = $comment
        WHERE Id = $id;
        """;

    // The score of one survey is the mean of its answers (Q5); the home figure is the mean of those means,
    // so every survey weighs the same even when the number of criteria in use has changed. An aggregate
    // without GROUP BY always returns one row: NULL average and count 0 when no survey is in the period.
    private const string SelectHomeStats = """
        WITH scored AS (
            SELECT AVG(a.Score) AS Average
            FROM surveys s
            JOIN survey_answers a ON a.SurveyId = s.Id
            WHERE s.Status = $completed AND s.CompletedAt >= $completedSince
            GROUP BY s.Id
        )
        SELECT AVG(Average) AS AverageScore,
               COUNT(*) AS SurveyCount,
               (SELECT COUNT(*) FROM surveys WHERE Status = $pending) AS PendingCount
        FROM scored;
        """;

    // The sum and the number of scores, not AVG: the division is then done in decimal, so the figure is exactly
    // SatisfactionSurvey.AverageScore.
    private const string SelectScoresByBooking = """
        SELECT s.BookingId, SUM(a.Score) AS TotalScore, COUNT(*) AS AnswerCount
        FROM surveys s
        JOIN survey_answers a ON a.SurveyId = s.Id
        WHERE s.BookingId IN (SELECT value FROM json_each($ids)) AND s.Status = $completed
        GROUP BY s.BookingId;
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public SurveyRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public int Add(SatisfactionSurvey survey)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertSurvey);
        command.AddParameter("$bookingId", survey.BookingId);
        command.AddParameter("$status", survey.Status.ToString());
        command.AddParameter("$createdAt", survey.CreatedAt);
        command.AddParameter("$completedAt", survey.CompletedAt);
        command.AddParameter("$recordedById", survey.RecordedById);
        command.AddParameter("$comment", survey.Comment);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            // Also the UNIQUE index on BookingId: the service checks ExistsForBooking first, so reaching it
            // means two requests raced, and the user cannot fix that by changing the input.
            throw new DataAccessException($"Không lưu được phiếu khảo sát của đặt phòng {survey.BookingId}.", exception);
        }
    }

    /// <inheritdoc />
    public bool ExistsForBooking(int bookingId)
    {
        using SqliteCommand command =
            _unitOfWork.CreateCommand("SELECT EXISTS (SELECT 1 FROM surveys WHERE BookingId = $bookingId);");
        command.AddParameter("$bookingId", bookingId);
        try
        {
            return Convert.ToInt64(command.ExecuteScalar()) == 1;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phiếu khảo sát.", exception);
        }
    }

    /// <inheritdoc />
    public SatisfactionSurvey? FindById(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectById);
        command.AddParameter("$id", id);
        return ReadSurveys(command).SingleOrDefault();
    }

    /// <inheritdoc />
    public IReadOnlyList<SatisfactionSurvey> GetList(SurveyStatus? status, DateTime? from, DateTime? to)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectList);
        command.AddParameter("$status", status?.ToString());
        command.AddParameter("$from", from?.Date);
        // The last second of the day: stored times have no fractions.
        command.AddParameter("$to", to?.Date.Add(new TimeSpan(23, 59, 59)));
        return ReadSurveys(command);
    }

    /// <inheritdoc />
    public void SaveCompletion(SatisfactionSurvey survey)
    {
        _unitOfWork.Execute(() =>
        {
            using SqliteCommand update = _unitOfWork.CreateCommand(UpdateCompletion);
            update.AddParameter("$id", survey.Id);
            update.AddParameter("$status", survey.Status.ToString());
            update.AddParameter("$completedAt", survey.CompletedAt);
            update.AddParameter("$recordedById", survey.RecordedById);
            update.AddParameter("$comment", survey.Comment);

            // One INSERT for all the scores: the VALUES list has one ($criterionN, $scoreN) pair per answer.
            // Only parameter names are generated; every value still goes in a parameter.
            using SqliteCommand insert = _unitOfWork.CreateCommand(
                "INSERT INTO survey_answers (SurveyId, CriterionId, Score) VALUES "
                + string.Join(", ", survey.Answers.Select((_, index) => $"($surveyId, $criterion{index}, $score{index})"))
                + ";");
            insert.AddParameter("$surveyId", survey.Id);
            for (int index = 0; index < survey.Answers.Count; index++)
            {
                insert.AddParameter($"$criterion{index}", survey.Answers[index].CriterionId);
                insert.AddParameter($"$score{index}", survey.Answers[index].Score);
            }

            try
            {
                update.ExecuteNonQuery();
                // "VALUES ;" is not valid SQL; only reachable if no criterion were in use when it was completed.
                if (survey.Answers.Count > 0)
                {
                    insert.ExecuteNonQuery();
                }
            }
            catch (SqliteException exception)
            {
                throw new DataAccessException($"Không lưu được kết quả phiếu khảo sát {survey.Id}.", exception);
            }
        });
    }

    /// <inheritdoc />
    public SurveyHomeStats GetHomeStats(DateTime completedSince)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectHomeStats);
        command.AddParameter("$completed", nameof(SurveyStatus.Completed));
        command.AddParameter("$pending", nameof(SurveyStatus.Pending));
        command.AddParameter("$completedSince", completedSince);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            reader.Read();
            int average = reader.GetOrdinal("AverageScore");
            return new SurveyHomeStats(
                reader.IsDBNull(average) ? null : (decimal)reader.GetDouble(average),
                reader.GetInt32("SurveyCount"),
                reader.GetInt32("PendingCount"));
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được số liệu khảo sát.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, decimal> GetAverageScoresByBooking(IReadOnlyCollection<int> bookingIds)
    {
        var averages = new Dictionary<int, decimal>();
        if (bookingIds.Count == 0)
        {
            return averages;
        }

        using SqliteCommand command = _unitOfWork.CreateCommand(SelectScoresByBooking);
        command.AddIdList("$ids", bookingIds);
        command.AddParameter("$completed", nameof(SurveyStatus.Completed));
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                averages.Add(
                    reader.GetInt32("BookingId"),
                    (decimal)reader.GetInt32("TotalScore") / reader.GetInt32("AnswerCount"));
            }

            return averages;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được điểm khảo sát.", exception);
        }
    }

    // Runs a query over the columns of SelectSurveys whose rows of one survey are next to each other.
    private static List<SatisfactionSurvey> ReadSurveys(SqliteCommand command)
    {
        try
        {
            var surveys = new List<SatisfactionSurvey>();
            using SqliteDataReader reader = command.ExecuteReader();
            bool hasRow = reader.Read();
            while (hasRow)
            {
                // The survey columns are the same on every row of a survey: read them from its first one.
                int surveyId = reader.GetInt32("Id");
                int bookingId = reader.GetInt32("BookingId");
                SurveyStatus status = Enum.Parse<SurveyStatus>(reader.GetString("Status"));
                DateTime createdAt = reader.GetDateTime("CreatedAt");
                DateTime? completedAt = reader.GetNullableDateTime("CompletedAt");
                int? recordedById = reader.GetNullableInt32("RecordedById");
                string comment = reader.GetString("Comment");

                var answers = new List<SurveyAnswer>();
                do
                {
                    int? criterionId = reader.GetNullableInt32("CriterionId");
                    if (criterionId is not null)
                    {
                        answers.Add(new SurveyAnswer(criterionId.Value, reader.GetInt32("Score")));
                    }

                    hasRow = reader.Read();
                }
                while (hasRow && reader.GetInt32("Id") == surveyId);

                surveys.Add(SatisfactionSurvey.Restore(
                    surveyId, bookingId, status, createdAt, completedAt, recordedById, comment, answers));
            }

            return surveys;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phiếu khảo sát.", exception);
        }
    }
}
