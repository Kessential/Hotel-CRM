namespace HotelCRM.Domain.Interfaces;

/// <summary>What the customer care subsystem needs to know about stays. Implemented by TV2 (StayLookup).</summary>
public interface IStayLookup
{
    /// <summary>L1, Q4: whether <paramref name="roomId"/> belongs to a booking of the customer that is checked in now.</summary>
    bool IsRoomInActiveStay(int customerId, int roomId);

    /// <summary>frm102: rooms of the customer's checked-in bookings, room id → room number, ordered by number. Empty if none.</summary>
    IReadOnlyDictionary<int, string> GetActiveRooms(int customerId);

    /// <summary>frm104 header of a ticket that names a room: the room number.</summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No room has this id ("Không tìm thấy phòng 99.").</exception>
    string GetRoomNumber(int roomId);

    /// <summary>
    /// frm103 grid: room numbers of many rooms in one query (tickets keep only RoomId).
    /// Ids with no room are left out. An empty list returns an empty dictionary without querying.
    /// </summary>
    IReadOnlyDictionary<int, string> GetRoomNumbers(IReadOnlyCollection<int> roomIds);

    /// <summary>
    /// frm105: customer, room and dates of many bookings in one query (surveys keep only BookingId).
    /// Ids with no booking are left out. An empty list returns an empty dictionary without querying.
    /// </summary>
    IReadOnlyDictionary<int, StaySummary> GetStays(IReadOnlyCollection<int> bookingIds);
}
