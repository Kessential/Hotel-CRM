namespace HotelCRM.Domain.Hotel.Queries;

/// <summary>A room offered in the booking form, with the current price of its type.</summary>
public sealed record RoomOption(int RoomId, string RoomNumber, string RoomTypeName, decimal PricePerNight);
