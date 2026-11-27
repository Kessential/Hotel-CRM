using HotelCRM.Domain.Hotel;

namespace HotelCRM.Domain.Customers.Queries;

/// <summary>One stay on the "Lưu trú" tab of frm201: a booking joined with its room and room type.</summary>
/// <param name="RatePerNight">Price fixed when the booking was made (Q8).</param>
/// <param name="TotalAmount">Nights x rate.</param>
public sealed record CustomerStayRow(
    int BookingId,
    string RoomNumber,
    string RoomTypeName,
    DateTime CheckInDate,
    DateTime CheckOutDate,
    int Nights,
    decimal RatePerNight,
    decimal TotalAmount,
    BookingStatus Status);
