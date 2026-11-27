namespace HotelCRM.Domain.Hotel;

/// <summary>Storage of rooms (tables <c>rooms</c> and <c>room_types</c>).</summary>
public interface IRoomRepository
{
    /// <summary>The room with this Id, together with its room type.</summary>
    /// <exception cref="Common.BusinessRuleException">There is no such room.</exception>
    Room GetRequired(int roomId);
}
