namespace HotelCRM.Domain.Hotel;

/// <summary>What a room is doing today, as the room map (frm202) shows it.</summary>
public enum RoomState
{
    /// <summary>No guest in the room and no booking waiting for it.</summary>
    Free,

    /// <summary>A guest is checked in.</summary>
    Occupied,

    /// <summary>No guest yet, but a reserved booking will start on or after today.</summary>
    Reserved,
}
