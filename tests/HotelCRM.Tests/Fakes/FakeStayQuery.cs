using HotelCRM.Domain.Hotel.Queries;
using HotelCRM.Domain.Paging;

namespace HotelCRM.Tests.Fakes;

/// <summary>Read side of the booking page; the StayService tests only use the write side, so every list is empty.</summary>
internal sealed class FakeStayQuery : IStayQuery
{
    public PagedResult<StayListRow> Search(StaySearch search, PageRequest page)
    {
        return new PagedResult<StayListRow>([], 0, page);
    }

    public IReadOnlyList<RoomTypeRow> GetRoomTypes()
    {
        return [];
    }

    public IReadOnlyList<RoomRow> GetRooms(int roomTypeId, DateTime today)
    {
        return [];
    }

    public IReadOnlyList<StayListRow> GetUpcomingStays(int roomTypeId, DateTime today)
    {
        return [];
    }

    public IReadOnlyList<RoomOption> GetRoomOptions()
    {
        return [];
    }

    public IReadOnlyList<CustomerOption> GetCustomerOptions()
    {
        return [];
    }
}
