using HotelCRM.Domain.Paging;

namespace HotelCRM.Domain.Hotel.Queries;

/// <summary>Read side of the booking page (frm203, UC08, BM5). Every method is one JOIN query.</summary>
public interface IStayQuery
{
    /// <summary>
    /// One page of bookings matching <paramref name="search"/>. Allowed sort keys: "code", "customer", "room",
    /// "checkin", "checkout", "nights", "total", "status"; any other key gives the default order (newest check-in first).
    /// </summary>
    PagedResult<StayListRow> Search(StaySearch search, PageRequest page);

    /// <summary>Every room type with its room counts (frm202 master), cheapest first.</summary>
    IReadOnlyList<RoomTypeRow> GetRoomTypes();

    /// <summary>Rooms of one type with their state on <paramref name="today"/>, ordered by number.</summary>
    IReadOnlyList<RoomRow> GetRooms(int roomTypeId, DateTime today);

    /// <summary>Bookings of one room type that are not cancelled and end on or after <paramref name="today"/>, soonest first.</summary>
    IReadOnlyList<StayListRow> GetUpcomingStays(int roomTypeId, DateTime today);

    /// <summary>Every room, ordered by type then number, for the booking form.</summary>
    IReadOnlyList<RoomOption> GetRoomOptions();

    /// <summary>Every customer, ordered by name, for the booking form.</summary>
    IReadOnlyList<CustomerOption> GetCustomerOptions();
}
