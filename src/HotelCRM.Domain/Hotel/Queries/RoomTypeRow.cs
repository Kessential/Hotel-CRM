namespace HotelCRM.Domain.Hotel.Queries;

/// <summary>One room type of frm202 (master) with counts of its rooms, read in one grouped query.</summary>
/// <param name="PricePerNight">Current price; bookings already made keep their own fixed rate (Q8).</param>
/// <param name="OccupiedCount">Rooms of this type with a guest checked in now.</param>
/// <param name="ImagePath">Picture of the type, or null.</param>
public sealed record RoomTypeRow(
    int RoomTypeId, string Name, decimal PricePerNight, int Capacity, int RoomCount, int OccupiedCount, string? ImagePath);
