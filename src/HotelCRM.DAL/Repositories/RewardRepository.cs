using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads and writes the reward catalogue in <c>rewards</c>. A reward has no rule that depends on time or on other
/// rows, so its constructor rebuilds it (it only checks the row itself, as the CHECKs of the table do); no Restore.
/// </summary>
public sealed class RewardRepository : IRewardRepository
{
    private const string SelectReward = """
        SELECT Id, Name, PointsCost, MinTier, Quantity, IsActive
        FROM rewards
        """;

    private const string InsertReward = """
        INSERT INTO rewards (Name, PointsCost, MinTier, Quantity, IsActive)
        VALUES ($name, $pointsCost, $minTier, $quantity, $isActive)
        RETURNING Id;
        """;

    private const string UpdateReward = """
        UPDATE rewards
        SET Name = $name, PointsCost = $pointsCost, MinTier = $minTier, Quantity = $quantity, IsActive = $isActive
        WHERE Id = $id;
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public RewardRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public IReadOnlyList<Reward> GetAll()
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectReward + " ORDER BY PointsCost, Name, Id;");
        return ReadRewards(command);
    }

    /// <inheritdoc />
    public Reward? FindById(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectReward + " WHERE Id = $id;");
        command.AddParameter("$id", id);
        return ReadRewards(command).SingleOrDefault();
    }

    /// <inheritdoc />
    public int Add(Reward reward)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertReward);
        AddFields(command, reward);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không lưu được quà \"{reward.Name}\".", exception);
        }
    }

    /// <inheritdoc />
    public void Update(Reward reward)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(UpdateReward);
        command.AddParameter("$id", reward.Id);
        AddFields(command, reward);
        try
        {
            // The new stock is written as a value, not as "Quantity - 1": the service read the reward in the same
            // transaction, which holds the write lock, so no one else changed it in between. CHECK (Quantity >= 0)
            // is the second barrier of Q10.
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không lưu được quà \"{reward.Name}\".", exception);
        }
    }

    private static void AddFields(SqliteCommand command, Reward reward)
    {
        command.AddParameter("$name", reward.Name);
        command.AddParameter("$pointsCost", reward.PointsCost);
        command.AddParameter("$minTier", reward.MinTier.Name);
        command.AddParameter("$quantity", reward.Quantity);
        command.AddParameter("$isActive", reward.IsActive ? 1 : 0);
    }

    private static List<Reward> ReadRewards(SqliteCommand command)
    {
        try
        {
            var rewards = new List<Reward>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rewards.Add(new Reward(
                    reader.GetInt32("Id"),
                    reader.GetString("Name"),
                    reader.GetInt32("PointsCost"),
                    MembershipTier.FromName(reader.GetString("MinTier")),
                    reader.GetInt32("Quantity"),
                    reader.GetInt32("IsActive") == 1));
            }

            return rewards;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được danh mục quà.", exception);
        }
    }
}
