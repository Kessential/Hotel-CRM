namespace HotelCRM.Domain.Hotel;

/// <summary>
/// Reads and writes the room catalogue in <c>room_types</c> and <c>rooms</c>; a room is always read with its type.
/// Implemented by the DAL (<c>RoomRepository</c>).
/// </summary>
public interface IRoomRepository
{
    /// <summary>Returns the room with the given Id, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Room? FindById(int id);

    /// <summary>
    /// Returns the rooms with the given Ids in one query, ordered by room number. Ids with no room are left out;
    /// an empty list returns an empty list without querying.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Room> FindByIds(IReadOnlyCollection<int> ids);

    /// <summary>
    /// Q4: the rooms of the customer's bookings that are checked in now, ordered by room number; empty if none.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Room> FindCheckedInRooms(int customerId);

    /// <summary>
    /// Every room type ordered by name, each with its rooms in <see cref="RoomType.Rooms"/> ordered by number
    /// (frm202, and the rooms to check for Q8). A type with no room yet is included with an empty list.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<RoomType> GetRoomTypes();

    /// <summary>The room type with the given Id and its rooms ordered by number, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    RoomType? FindRoomType(int id);

    /// <summary>
    /// The room map (frm202): every room ordered by floor then number, each with the booking that decides its
    /// state on <paramref name="today"/>, in one JOIN query. A checked-in booking wins; otherwise the earliest
    /// reserved booking checking out after <paramref name="today"/> (a late guest keeps the room); otherwise free.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<RoomMapRow> GetRoomMap(DateTime today);

    /// <summary>Saves a new room type and returns the Id SQLite gave it; <see cref="RoomType.Id"/> is ignored.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written, for example the name is already used.</exception>
    int AddRoomType(RoomType roomType);

    /// <summary>
    /// Writes the name, price and capacity of an existing room type. Bookings already made keep the price they
    /// copied (Q8), so a new price applies to new bookings only.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written, for example the name is already used.</exception>
    void UpdateRoomType(RoomType roomType);

    /// <summary>Saves a new room in its <see cref="Room.RoomType"/> and returns the Id SQLite gave it; <see cref="Room.Id"/> is ignored.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written, for example the number is already used.</exception>
    int AddRoom(Room room);

    /// <summary>Writes the number, floor and type of an existing room.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written, for example the number is already used.</exception>
    void UpdateRoom(Room room);
}
