namespace HotelCRM.Domain.Hotel.Queries;

/// <summary>One row of the booking list: a booking joined with its customer, room and room type in one query.</summary>
/// <param name="RatePerNight">Price fixed when the booking was made (Q8).</param>
/// <param name="TotalAmount">Nights x rate.</param>
public sealed record StayListRow(
    int BookingId,
    int CustomerId,
    string CustomerName,
    string RoomNumber,
    string RoomTypeName,
    DateTime CheckInDate,
    DateTime CheckOutDate,
    int Nights,
    decimal RatePerNight,
    decimal TotalAmount,
    BookingStatus Status);
