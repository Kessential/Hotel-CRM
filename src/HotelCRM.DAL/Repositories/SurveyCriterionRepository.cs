using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Surveys;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>Reads the survey criteria from <c>survey_criteria</c>.</summary>
public sealed class SurveyCriterionRepository : ISurveyCriterionRepository
{
    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public SurveyCriterionRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public IReadOnlyList<SurveyCriterion> GetActive()
    {
        // Display order is the order of the BM3 rows, which the seed gives as Id 1-5.
        using SqliteCommand command = _unitOfWork.CreateCommand(
            "SELECT Id, Name, IsActive FROM survey_criteria WHERE IsActive = 1 ORDER BY Id;");
        try
        {
            var criteria = new List<SurveyCriterion>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                criteria.Add(new SurveyCriterion(
                    reader.GetInt32("Id"), reader.GetString("Name"), reader.GetInt32("IsActive") == 1));
            }

            return criteria;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được danh sách tiêu chí khảo sát.", exception);
        }
    }
}
