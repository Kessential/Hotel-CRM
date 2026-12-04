namespace HotelCRM.Domain.Hotel;

/// <summary>
/// Filter bar of the booking grid (frm203): every condition that is set must hold. An empty filter matches every
/// booking.
/// </summary>
/// <param name="From">The stay has at least one night on or after this day; null means no lower bound.</param>
/// <param name="To">The stay starts on or before this day; null means no upper bound.</param>
/// <param name="Status">Only bookings in this status; null means every status.</param>
/// <param name="CustomerKeyword">Part of the customer's name or phone; null or blank means any customer.</param>
public sealed record BookingFilter(
    DateTime? From = null,
    DateTime? To = null,
    BookingStatus? Status = null,
    string? CustomerKeyword = null);
