using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.BLL.Queries;

/// <summary>
/// Answers the customer care subsystem's questions about rooms and stays (L1 Q4, frm102–frm105). Built on the
/// room and booking repositories only, not on <c>StayService</c>. Every method is one query and opens no
/// transaction, so a call joins the caller's.
/// </summary>
public sealed class StayLookup : IStayLookup
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;

    /// <summary>Creates the lookup on the request's room and booking repositories.</summary>
    public StayLookup(IRoomRepository rooms, IBookingRepository bookings)
    {
        _rooms = rooms;
        _bookings = bookings;
    }

    /// <summary>
    /// Q4: looks up the rooms the customer is checked in to now; the room must be one of them. A room of a
    /// reserved or checked-out booking does not count.
    /// </summary>
    public bool IsRoomInActiveStay(int customerId, int roomId)
    {
        return _rooms.FindCheckedInRooms(customerId).Any(room => room.Id == roomId);
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, string> GetActiveRooms(int customerId)
    {
        // The repository orders by room number; a new Dictionary keeps that insertion order when enumerated.
        return _rooms.FindCheckedInRooms(customerId).ToDictionary(room => room.Id, room => room.Number);
    }

    /// <inheritdoc />
    public string GetRoomNumber(int roomId)
    {
        Room room = _rooms.FindById(roomId)
            ?? throw new BusinessRuleException($"Không tìm thấy phòng {roomId}.");
        return room.Number;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, string> GetRoomNumbers(IReadOnlyCollection<int> roomIds)
    {
        return _rooms.FindByIds(roomIds).ToDictionary(room => room.Id, room => room.Number);
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, StaySummary> GetStays(IReadOnlyCollection<int> bookingIds)
    {
        return _bookings.GetStaySummaries(bookingIds).ToDictionary(stay => stay.BookingId);
    }
}
