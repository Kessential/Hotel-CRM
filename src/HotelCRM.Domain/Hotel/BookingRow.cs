namespace HotelCRM.Domain.Hotel;

/// <summary>
/// One row of the booking grid (frm203) and of the "Lưu trú" tab of the customer profile (frm201); each column is
/// a field of BM5. <see cref="RatePerNight"/> is the price fixed at booking time, not the room type's current price.
/// </summary>
/// <param name="Id">Booking Id, shown as "Mã ĐP".</param>
/// <param name="CustomerId">Guest.</param>
/// <param name="CustomerName">Full name of the guest.</param>
/// <param name="RoomId">Booked room.</param>
/// <param name="RoomNumber">Number of the booked room.</param>
/// <param name="RoomTypeName">Name of the room's type.</param>
/// <param name="CheckInDate">Arrival day.</param>
/// <param name="CheckOutDate">Departure day.</param>
/// <param name="Nights">Number of booked nights.</param>
/// <param name="RatePerNight">Price of one night fixed at booking time, in VND.</param>
/// <param name="Amount"><paramref name="Nights"/> x <paramref name="RatePerNight"/>, in VND.</param>
/// <param name="Status">Current status; the page shows its Vietnamese name and locks the row buttons by it.</param>
public sealed record BookingRow(
    int Id,
    int CustomerId,
    string CustomerName,
    int RoomId,
    string RoomNumber,
    string RoomTypeName,
    DateTime CheckInDate,
    DateTime CheckOutDate,
    int Nights,
    decimal RatePerNight,
    decimal Amount,
    BookingStatus Status)
{
    /// <summary>
    /// The guest is still in the room after the check-out day ("Quá hạn trả"): checked in, and the check-out day is
    /// before <paramref name="today"/>. The desk has to check the guest out or extend the stay.
    /// </summary>
    public bool IsOverdue(DateTime today) => Status == BookingStatus.CheckedIn && CheckOutDate.Date < today.Date;

    /// <summary>
    /// The guest should leave today or is overdue: checked in, and the check-out day is on or before
    /// <paramref name="today"/>. The "Cần trả phòng" group of the home page.
    /// </summary>
    public bool IsDueOut(DateTime today) => Status == BookingStatus.CheckedIn && CheckOutDate.Date <= today.Date;
}
