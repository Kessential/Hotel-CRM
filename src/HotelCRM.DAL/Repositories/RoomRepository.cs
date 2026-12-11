using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads and writes the room catalogue: rooms from <c>rooms</c>, each with its type from <c>room_types</c> in the
/// same query (JOIN). Rooms and room types have no time-dependent rule, so their constructors rebuild them; no
/// Restore is needed.
/// </summary>
public sealed class RoomRepository : IRoomRepository
{
    private const string SelectRoom = """
        SELECT r.Id, r.Number, r.Floor,
               t.Id AS RoomTypeId, t.Name AS RoomTypeName, t.PricePerNight, t.Capacity
        FROM rooms r
        JOIN room_types t ON t.Id = r.RoomTypeId
        """;

    // LEFT JOIN so that a type with no room yet still has its row (room columns NULL); the page shows it with 0 rooms.
    private const string SelectTypesWithRooms = """
        SELECT t.Id AS RoomTypeId, t.Name AS RoomTypeName, t.PricePerNight, t.Capacity,
               r.Id, r.Number, r.Floor
        FROM room_types t
        LEFT JOIN rooms r ON r.RoomTypeId = t.Id
        """;

    // The subquery picks one booking per room: checked-in first, then the earliest reserved one that still has a night
    // from today (a late guest keeps the room). LEFT JOIN so that a free room still has its row (booking columns NULL).
    private const string SelectRoomMap = """
        SELECT r.Id, r.Number, r.Floor, t.Name AS RoomTypeName,
               b.Id AS BookingId, b.Status, c.FullName, b.CheckInDate, b.CheckOutDate
        FROM rooms r
        JOIN room_types t ON t.Id = r.RoomTypeId
        LEFT JOIN bookings b ON b.Id = (
            SELECT b2.Id FROM bookings b2
            WHERE b2.RoomId = r.Id
              AND (b2.Status = 'CheckedIn' OR (b2.Status = 'Reserved' AND b2.CheckOutDate > $today))
            ORDER BY b2.Status = 'CheckedIn' DESC, b2.CheckInDate
            LIMIT 1)
        LEFT JOIN customers c ON c.Id = b.CustomerId
        ORDER BY r.Floor, r.Number;
        """;

    private const string InsertRoomType = """
        INSERT INTO room_types (Name, PricePerNight, Capacity) VALUES ($name, $pricePerNight, $capacity)
        RETURNING Id;
        """;

    private const string UpdateRoomTypeSql = """
        UPDATE room_types SET Name = $name, PricePerNight = $pricePerNight, Capacity = $capacity WHERE Id = $id;
        """;

    private const string InsertRoom = """
        INSERT INTO rooms (Number, Floor, RoomTypeId) VALUES ($number, $floor, $roomTypeId)
        RETURNING Id;
        """;

    private const string UpdateRoomSql = """
        UPDATE rooms SET Number = $number, Floor = $floor, RoomTypeId = $roomTypeId WHERE Id = $id;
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

    /// <inheritdoc />
    public IReadOnlyList<RoomType> GetRoomTypes()
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(
            SelectTypesWithRooms + " ORDER BY t.Name, t.Id, r.Number;");
        return ReadTypesWithRooms(command);
    }

    /// <inheritdoc />
    public IReadOnlyList<RoomMapRow> GetRoomMap(DateTime today)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectRoomMap);
        command.AddDateParameter("$today", today);
        try
        {
            var rows = new List<RoomMapRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                string? status = reader.GetNullableString("Status");
                rows.Add(new RoomMapRow(
                    reader.GetInt32("Id"),
                    reader.GetString("Number"),
                    reader.GetInt32("Floor"),
                    reader.GetString("RoomTypeName"),
                    status is null ? null : Enum.Parse<BookingStatus>(status),
                    reader.GetNullableString("FullName"),
                    reader.GetNullableDate("CheckInDate"),
                    reader.GetNullableDate("CheckOutDate"),
                    reader.GetNullableInt32("BookingId")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được sơ đồ phòng.", exception);
        }
    }

    /// <inheritdoc />
    public RoomType? FindRoomType(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(
            SelectTypesWithRooms + " WHERE t.Id = $id ORDER BY r.Number;");
        command.AddParameter("$id", id);
        return ReadTypesWithRooms(command).SingleOrDefault();
    }

    /// <inheritdoc />
    public int AddRoomType(RoomType roomType)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertRoomType);
        AddRoomTypeFields(command, roomType);
        return Convert.ToInt32(Run(command, scalar: true, $"Không lưu được loại phòng {roomType.Name}."));
    }

    /// <inheritdoc />
    public void UpdateRoomType(RoomType roomType)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(UpdateRoomTypeSql);
        command.AddParameter("$id", roomType.Id);
        AddRoomTypeFields(command, roomType);
        Run(command, scalar: false, $"Không lưu được loại phòng {roomType.Name}.");
    }

    /// <inheritdoc />
    public int AddRoom(Room room)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertRoom);
        AddRoomFields(command, room);
        return Convert.ToInt32(Run(command, scalar: true, $"Không lưu được phòng {room.Number}."));
    }

    /// <inheritdoc />
    public void UpdateRoom(Room room)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(UpdateRoomSql);
        command.AddParameter("$id", room.Id);
        AddRoomFields(command, room);
        Run(command, scalar: false, $"Không lưu được phòng {room.Number}.");
    }

    // The columns are INTEGER VND (06-erd.md); Microsoft.Data.Sqlite would store a decimal as TEXT, so the price
    // is passed as a whole number. Prices in VND have no fraction.
    private static void AddRoomTypeFields(SqliteCommand command, RoomType roomType)
    {
        command.AddParameter("$name", roomType.Name);
        command.AddParameter("$pricePerNight", decimal.ToInt64(roomType.PricePerNight));
        command.AddParameter("$capacity", roomType.Capacity);
    }

    private static void AddRoomFields(SqliteCommand command, Room room)
    {
        command.AddParameter("$number", room.Number);
        command.AddParameter("$floor", room.Floor);
        command.AddParameter("$roomTypeId", room.RoomType.Id);
    }

    // One place for the write error: a UNIQUE name or number already used is the usual cause. Insert returns the
    // Id of RETURNING; update returns nothing (no "0 rows" check: the service loaded the row first).
    private static object? Run(SqliteCommand command, bool scalar, string message)
    {
        try
        {
            return scalar ? command.ExecuteScalar() : command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException(message, exception);
        }
    }

    private static List<RoomType> ReadTypesWithRooms(SqliteCommand command)
    {
        try
        {
            // Rows come grouped by type: one RoomType per type, then each room registers itself in it.
            var types = new List<RoomType>();
            RoomType? current = null;
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                int typeId = reader.GetInt32("RoomTypeId");
                if (current?.Id != typeId)
                {
                    current = ReadRoomType(reader, typeId);
                    types.Add(current);
                }

                if (reader.GetNullableInt32("Id") is { } roomId)
                {
                    _ = new Room(roomId, reader.GetString("Number"), reader.GetInt32("Floor"), current);
                }
            }

            return types;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được danh mục loại phòng.", exception);
        }
    }

    private static RoomType ReadRoomType(SqliteDataReader reader, int typeId)
    {
        return new RoomType(
            typeId,
            reader.GetString("RoomTypeName"),
            reader.GetInt64(reader.GetOrdinal("PricePerNight")),
            reader.GetInt32("Capacity"));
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
                    type = ReadRoomType(reader, typeId);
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
