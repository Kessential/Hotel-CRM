using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Loyalty;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads and writes redemptions in <c>reward_redemptions</c>. Saved redemptions are rebuilt with
/// <see cref="RewardRedemption.Restore"/>, so a cancelled one comes back cancelled.
/// </summary>
public sealed class RewardRedemptionRepository : IRewardRedemptionRepository
{
    private const string InsertRedemption = """
        INSERT INTO reward_redemptions (CustomerId, RewardId, PointsSpent, RedeemedAt, Status, ProcessedById)
        VALUES ($customerId, $rewardId, $pointsSpent, $redeemedAt, $status, $processedById)
        RETURNING Id;
        """;

    // One JOIN for the reward names of the whole tab.
    private const string SelectRows = """
        SELECT d.Id, d.RedeemedAt, d.RewardId, r.Name AS RewardName, d.PointsSpent, d.Status
        FROM reward_redemptions d
        JOIN rewards r ON r.Id = d.RewardId
        WHERE d.CustomerId = $customerId
        ORDER BY d.RedeemedAt DESC, d.Id DESC;
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public RewardRedemptionRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public RewardRedemption? FindById(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand("""
            SELECT Id, CustomerId, RewardId, PointsSpent, RedeemedAt, Status, ProcessedById
            FROM reward_redemptions
            WHERE Id = $id;
            """);
        command.AddParameter("$id", id);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            if (!reader.Read())
            {
                return null;
            }

            return RewardRedemption.Restore(
                reader.GetInt32("Id"),
                reader.GetInt32("CustomerId"),
                reader.GetInt32("RewardId"),
                reader.GetInt32("PointsSpent"),
                reader.GetDateTime("RedeemedAt"),
                reader.GetInt32("ProcessedById"),
                Enum.Parse<RedemptionStatus>(reader.GetString("Status")));
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được lượt đổi quà {id}.", exception);
        }
    }

    /// <inheritdoc />
    public int Add(RewardRedemption redemption)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertRedemption);
        command.AddParameter("$customerId", redemption.CustomerId);
        command.AddParameter("$rewardId", redemption.RewardId);
        command.AddParameter("$pointsSpent", redemption.PointsSpent);
        command.AddParameter("$redeemedAt", redemption.RedeemedAt);
        command.AddParameter("$status", redemption.Status.ToString());
        command.AddParameter("$processedById", redemption.ProcessedById);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lưu được lượt đổi quà mới.", exception);
        }
    }

    /// <inheritdoc />
    public void Update(RewardRedemption redemption)
    {
        // Only the status changes; customer, reward, points and time are history (Q10).
        using SqliteCommand command = _unitOfWork.CreateCommand(
            "UPDATE reward_redemptions SET Status = $status WHERE Id = $id;");
        command.AddParameter("$id", redemption.Id);
        command.AddParameter("$status", redemption.Status.ToString());
        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không lưu được lượt đổi quà {redemption.Id}.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<RedemptionRow> GetByCustomer(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectRows);
        command.AddParameter("$customerId", customerId);
        try
        {
            var rows = new List<RedemptionRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new RedemptionRow(
                    reader.GetInt32("Id"),
                    reader.GetDateTime("RedeemedAt"),
                    reader.GetInt32("RewardId"),
                    reader.GetString("RewardName"),
                    reader.GetInt32("PointsSpent"),
                    Enum.Parse<RedemptionStatus>(reader.GetString("Status"))));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được lượt đổi quà của khách hàng {customerId}.", exception);
        }
    }
}
