using HotelCRM.Domain.Hotel;

namespace HotelCRM.BLL.Services;

/// <summary>The stay figures of the home page (frm001).</summary>
/// <param name="InHouseCount">Bookings that are checked in now.</param>
/// <param name="InHouse">Those bookings, by room number; at most one page of 100.</param>
/// <param name="ArrivingToday">Reserved bookings whose check-in day is today, by room number.</param>
public sealed record StayHomeStats(
    int InHouseCount,
    IReadOnlyList<BookingRow> InHouse,
    IReadOnlyList<BookingRow> ArrivingToday);
