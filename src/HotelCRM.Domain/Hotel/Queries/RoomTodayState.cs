namespace HotelCRM.Domain.Hotel.Queries;

/// <summary>What a room looks like at the front desk today (frm202 detail).</summary>
public enum RoomTodayState
{
    /// <summary>No guest in the room and nobody arriving today.</summary>
    Free,

    /// <summary>A reserved guest is due to check in today.</summary>
    ArrivingToday,

    /// <summary>A guest is checked in.</summary>
    Occupied,
}
