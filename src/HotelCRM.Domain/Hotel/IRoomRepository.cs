namespace HotelCRM.Domain.Hotel;

/// <summary>Storage of rooms (tables <c>rooms</c> and <c>room_types</c>).</summary>
public interface IRoomRepository
{
    /// <summary>The room with this Id, together with its room type.</summary>
    /// <exception cref="Common.BusinessRuleException">There is no such room.</exception>
    Room GetRequired(int roomId);

    /// <summary>The room type with this Id.</summary>
    /// <exception cref="Common.BusinessRuleException">There is no such room type.</exception>
    RoomType GetRequiredType(int roomTypeId);

    /// <summary>Writes back a changed room type (picture).</summary>
    void SaveType(RoomType roomType);
}
