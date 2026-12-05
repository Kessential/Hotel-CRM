namespace HotelCRM.Domain.Customers;

/// <summary>One checked-out booking and the customer who stayed, for report R5.</summary>
/// <param name="BookingId">The booking.</param>
/// <param name="CustomerId">Its customer.</param>
public sealed record CheckedOutBookingRow(int BookingId, int CustomerId);
