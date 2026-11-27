namespace HotelCRM.Domain.Hotel.Queries;

/// <summary>One room of a type (frm202 detail) with its state today.</summary>
/// <param name="GuestName">Guest in the room or arriving today; null when the room is free.</param>
public sealed record RoomRow(int RoomId, string Number, int Floor, RoomTodayState State, string? GuestName);
