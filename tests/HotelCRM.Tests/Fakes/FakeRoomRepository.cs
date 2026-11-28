using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;

namespace HotelCRM.Tests.Fakes;

/// <summary>Rooms kept in a list.</summary>
internal sealed class FakeRoomRepository : IRoomRepository
{
    public List<Room> Items { get; } = new();

    public Room GetRequired(int roomId)
    {
        return Items.FirstOrDefault(r => r.Id == roomId)
            ?? throw new BusinessRuleException($"Room {roomId} does not exist.");
    }

    public RoomType GetRequiredType(int roomTypeId)
    {
        return Items.Select(r => r.RoomType).FirstOrDefault(t => t.Id == roomTypeId)
            ?? throw new BusinessRuleException($"Room type {roomTypeId} does not exist.");
    }

    public void SaveType(RoomType roomType)
    {
    }
}
