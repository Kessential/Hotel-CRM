using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;

namespace HotelCRM.Domain.Hotel;

/// <summary>
/// Reads and writes bookings in <c>bookings</c>. Implemented by the DAL (<c>BookingRepository</c>). A booking is
/// never deleted, only cancelled.
/// </summary>
public interface IBookingRepository
{
    /// <summary>
    /// frm105 (through <c>IStayLookup.GetStays</c>): customer name, room number and booked dates of many bookings,
    /// in one JOIN query. Ids with no booking are left out; an empty list returns an empty list without querying.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<StaySummary> GetStaySummaries(IReadOnlyCollection<int> bookingIds);

    /// <summary>Returns the booking with the given Id, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Booking? FindById(int id);

    /// <summary>
    /// Q8 lookup: the bookings, in any status, whose dates touch the days from <paramref name="checkInDate"/> to
    /// <paramref name="checkOutDate"/>, and the checked-in stays that began by then whatever their check-out day (a
    /// guest past the check-out day still holds the room), of one room or of every room when <paramref name="roomId"/>
    /// is null. This is
    /// only a wide first cut; <see cref="Room.IsAvailable"/> and <see cref="Room.EnsureAvailable"/> decide which of
    /// them really block the room.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Booking> FindForDates(DateTime checkInDate, DateTime checkOutDate, int? roomId);

    /// <summary>Q13 lookup: whether the customer has at least one booking, in any status (cancelled ones too).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    bool HasAnyForCustomer(int customerId);

    /// <summary>
    /// One page of the booking grid (frm203) for <paramref name="filter"/>, with the number of bookings that match
    /// it, in one JOIN with customers, rooms and room types. Sort keys are the property names of
    /// <see cref="BookingRow"/>; an unknown key sorts by Id.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    PagedResult<BookingRow> SearchPage(BookingFilter filter, PageRequest page);

    /// <summary>
    /// One booking as a grid row (guest name, room number, type, nights, amount), in one JOIN query: the header of
    /// the stay detail of frm203. Null when there is no booking with this Id.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    BookingRow? FindRow(int id);

    /// <summary>All checked-in stays and reservations eligible for check-in today, ordered by room.</summary>
    IReadOnlyList<BookingRow> GetHomeBookings(DateTime today);

    /// <summary>Every booking of one customer, latest check-in first ("Lưu trú" tab of frm201).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<BookingRow> GetByCustomer(int customerId);

    /// <summary>Saves a new booking and returns the Id SQLite gave it; <see cref="Booking.Id"/> is ignored.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written.</exception>
    int Add(Booking booking);

    /// <summary>
    /// Writes the status and the check-in/check-out times of an existing booking (<see cref="Booking.CheckIn"/>,
    /// <see cref="Booking.CheckOut"/>, <see cref="Booking.Cancel"/>). Dates and price never change.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written.</exception>
    void Update(Booking booking);
}
