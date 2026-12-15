namespace HotelCRM.Domain.Hotel;

/// <summary>
/// One room on the room map (frm202) with the booking that decides its state today: the checked-in booking if
/// there is one, otherwise the earliest reserved booking that checks out after today. Read in one JOIN query.
/// </summary>
/// <param name="RoomId">Id of the room.</param>
/// <param name="Number">Room number, for example "305".</param>
/// <param name="Floor">Floor of the room.</param>
/// <param name="RoomTypeName">Name of the room type.</param>
/// <param name="BookingStatus">Status of the deciding booking; null when the room has none (free).</param>
/// <param name="CustomerName">Guest of the deciding booking; null when the room has none.</param>
/// <param name="CheckInDate">Check-in day of the deciding booking; null when the room has none.</param>
/// <param name="CheckOutDate">Check-out day of the deciding booking; null when the room has none.</param>
/// <param name="BookingId">Id of the deciding booking, so a room cell can check the guest in or out; null when free.</param>
public sealed record RoomMapRow(
    int RoomId,
    string Number,
    int Floor,
    string RoomTypeName,
    BookingStatus? BookingStatus,
    string? CustomerName,
    DateTime? CheckInDate,
    DateTime? CheckOutDate,
    int? BookingId)
{
    /// <summary>Free, occupied or reserved, from the deciding booking.</summary>
    public RoomState State => BookingStatus switch
    {
        Hotel.BookingStatus.CheckedIn => RoomState.Occupied,
        Hotel.BookingStatus.Reserved => RoomState.Reserved,
        _ => RoomState.Free,
    };

    /// <summary>
    /// The guest in the room is past the check-out day ("Quá hạn trả"), as <see cref="BookingRow.IsOverdue"/>.
    /// </summary>
    public bool IsOverdue(DateTime today) => State == RoomState.Occupied && CheckOutDate!.Value.Date < today.Date;

    /// <summary>
    /// The reserved guest may be checked in today: the check-in day has come. The map lists a reservation only while it
    /// has a night left, so the check-in window of Q8 (check-in day up to the check-out day) is open.
    /// </summary>
    public bool IsArrivalDue(DateTime today) => State == RoomState.Reserved && CheckInDate!.Value.Date <= today.Date;
}
