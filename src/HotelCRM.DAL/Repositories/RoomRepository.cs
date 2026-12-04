using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads rooms from <c>rooms</c>, each with its type from <c>room_types</c> in the same query (JOIN).
/// Rooms and room types have no time-dependent rule, so their constructors rebuild them; no Restore is needed.
/// </summary>
public sealed class RoomRepository : IRoomRepository
{
    private const string SelectRoom = """
        SELECT r.Id, r.Number, r.Floor,
               t.Id AS RoomTypeId, t.Name AS RoomTypeName, t.PricePerNight, t.Capacity
        FROM rooms r
        JOIN room_types t ON t.Id = r.RoomTypeId
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public RoomRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public Room? FindById(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectRoom + " WHERE r.Id = $id;");
        command.AddParameter("$id", id);
        return ReadRooms(command).SingleOrDefault();
    }

    /// <inheritdoc />
    public IReadOnlyList<Room> FindByIds(IReadOnlyCollection<int> ids)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        using SqliteCommand command = _unitOfWork.CreateCommand(
            SelectRoom + " WHERE r.Id IN (SELECT value FROM json_each($ids)) ORDER BY r.Number;");
        command.AddIdList("$ids", ids);
        return ReadRooms(command);
    }

    /// <inheritdoc />
    public IReadOnlyList<Room> FindCheckedInRooms(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectRoom + """
             JOIN bookings b ON b.RoomId = r.Id
            WHERE b.CustomerId = $customerId AND b.Status = $checkedIn
            ORDER BY r.Number;
            """);
        command.AddParameter("$customerId", customerId);
        command.AddParameter("$checkedIn", nameof(BookingStatus.CheckedIn));
        return ReadRooms(command);
    }

    private static List<Room> ReadRooms(SqliteCommand command)
    {
        try
        {
            // Rooms of the same type share one RoomType object, as in the catalogue (aggregation, 07 4.1).
            var types = new Dictionary<int, RoomType>();
            var rooms = new List<Room>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                int typeId = reader.GetInt32("RoomTypeId");
                if (!types.TryGetValue(typeId, out RoomType? type))
                {
                    type = new RoomType(
                        typeId,
                        reader.GetString("RoomTypeName"),
                        reader.GetInt64(reader.GetOrdinal("PricePerNight")),
                        reader.GetInt32("Capacity"));
                    types[typeId] = type;
                }

                rooms.Add(new Room(reader.GetInt32("Id"), reader.GetString("Number"), reader.GetInt32("Floor"), type));
            }

            return rooms;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phòng.", exception);
        }
    }
}
