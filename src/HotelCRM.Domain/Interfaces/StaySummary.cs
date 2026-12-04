namespace HotelCRM.Domain.Interfaces;

/// <summary>One stay as the survey page shows it. Dates are the booked check-in and check-out dates.</summary>
public sealed record StaySummary(
    int BookingId, int CustomerId, string CustomerName, string RoomNumber, DateTime CheckInDate, DateTime CheckOutDate);
