namespace HotelCRM.Domain.Hotel;

/// <summary>
/// Reads rooms, each with its room type, from <c>rooms</c> and <c>room_types</c>. Implemented by the DAL
/// (<c>RoomRepository</c>). Read only for now: the room catalogue page (frm202) comes with <c>StayService</c>.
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
}
