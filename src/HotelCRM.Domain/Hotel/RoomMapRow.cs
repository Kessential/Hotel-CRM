namespace HotelCRM.Domain.Hotel;

/// <summary>
/// One room on the room map (frm202) with the booking that decides its state today: the checked-in booking if
/// there is one, otherwise the nearest reserved booking that starts on or after today. Read in one JOIN query.
/// </summary>
/// <param name="RoomId">Id of the room.</param>
/// <param name="Number">Room number, for example "305".</param>
/// <param name="Floor">Floor of the room.</param>
/// <param name="RoomTypeName">Name of the room type.</param>
/// <param name="BookingStatus">Status of the deciding booking; null when the room has none (free).</param>
/// <param name="CustomerName">Guest of the deciding booking; null when the room has none.</param>
/// <param name="CheckInDate">Check-in day of the deciding booking; null when the room has none.</param>
/// <param name="CheckOutDate">Check-out day of the deciding booking; null when the room has none.</param>
public sealed record RoomMapRow(
    int RoomId,
    string Number,
    int Floor,
    string RoomTypeName,
    BookingStatus? BookingStatus,
    string? CustomerName,
    DateTime? CheckInDate,
    DateTime? CheckOutDate)
{
    /// <summary>Free, occupied or reserved, from the deciding booking.</summary>
    public RoomState State => BookingStatus switch
    {
        Hotel.BookingStatus.CheckedIn => RoomState.Occupied,
        Hotel.BookingStatus.Reserved => RoomState.Reserved,
        _ => RoomState.Free,
    };
}
