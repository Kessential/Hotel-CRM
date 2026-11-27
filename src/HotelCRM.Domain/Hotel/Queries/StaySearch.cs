namespace HotelCRM.Domain.Hotel.Queries;

/// <summary>Filter of the booking list on frm203 (UC08).</summary>
/// <param name="Keyword">Part of the booking code number, customer name or room number; empty means no filter.</param>
/// <param name="Status">Status to keep, or null for every status.</param>
public sealed record StaySearch(string? Keyword, BookingStatus? Status);
