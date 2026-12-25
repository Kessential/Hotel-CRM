using HotelCRM.Domain.Hotel;

namespace HotelCRM.BLL.Services;

/// <summary>The stay figures of the home page (frm001).</summary>
/// <param name="InHouseCount">Bookings that are checked in now.</param>
/// <param name="InHouse">All checked-in bookings, by room number.</param>
/// <param name="ArrivingToday">Reserved bookings whose check-in day is today, by room number.</param>
/// <param name="LateArrivals">Past the arrival date, still eligible for check-in.</param>
/// <param name="DueOut">
/// Checked-in bookings that leave today or are overdue (<see cref="BookingRow.IsDueOut"/>), the earliest check-out
/// day first, so the overdue guests come on top.
/// </param>
public sealed record StayHomeStats(
    int InHouseCount,
    IReadOnlyList<BookingRow> InHouse,
    IReadOnlyList<BookingRow> ArrivingToday,
    IReadOnlyList<BookingRow> LateArrivals,
    IReadOnlyList<BookingRow> DueOut);
