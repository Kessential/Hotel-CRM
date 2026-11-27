namespace HotelCRM.Domain.Customers.Queries;

/// <summary>Customer and stay figures of the home page block (frm001), read in one query.</summary>
/// <param name="CustomerCount">Registered customers.</param>
/// <param name="InHouseCount">Bookings checked in now.</param>
/// <param name="ArrivalsToday">Reserved bookings whose check-in day is today.</param>
/// <param name="DeparturesToday">Checked-in bookings whose check-out day is today.</param>
public sealed record HomeStats(int CustomerCount, int InHouseCount, int ArrivalsToday, int DeparturesToday);
