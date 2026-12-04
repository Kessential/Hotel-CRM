using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Hotel;

/// <summary>
/// Reads bookings from <c>bookings</c>. Implemented by the DAL (<c>BookingRepository</c>). Only the stay list of
/// the survey page for now; loading and saving <see cref="Booking"/> comes with <c>StayService</c> (UC08).
/// </summary>
public interface IBookingRepository
{
    /// <summary>
    /// frm105 (through <c>IStayLookup.GetStays</c>): customer name, room number and booked dates of many bookings,
    /// in one JOIN query. Ids with no booking are left out; an empty list returns an empty list without querying.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<StaySummary> GetStaySummaries(IReadOnlyCollection<int> bookingIds);
}
