using HotelCRM.Business.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Customers;

/// <summary>Pictures of room types (frm202): the service hands back the old path, and an unsafe path changes nothing.</summary>
public class RoomTypeImageTests
{
    private readonly RoomType _suite = new(4, "Suite", 4_500_000m, 4);
    private readonly StayService _service;

    public RoomTypeImageTests()
    {
        FakeRoomRepository rooms = new();
        rooms.Items.Add(new Room(1, "601", 6, _suite));
        _service = new StayService(new FakeBookingRepository(), rooms, new FakeCustomerRepository(), new FakePointLedger(), new FakeStayQuery());
    }

    [Fact]
    public void ChangeRoomTypeImage_NewPicture_ReturnsThePreviousOne()
    {
        _service.ChangeRoomTypeImage(4, "/img/rooms/suite.jpg");

        string? previous = _service.ChangeRoomTypeImage(4, "/uploads/room-types/9c1e.jpg");

        Assert.Equal("/img/rooms/suite.jpg", previous);
        Assert.Equal("/uploads/room-types/9c1e.jpg", _suite.ImagePath);
    }

    [Fact]
    public void ChangeRoomTypeImage_PathOutsideTheSite_ThrowsAndKeepsThePicture()
    {
        _service.ChangeRoomTypeImage(4, "/img/rooms/suite.jpg");

        Assert.Throws<ValidationException>(() => _service.ChangeRoomTypeImage(4, "https://example.com/suite.jpg"));

        Assert.Equal("/img/rooms/suite.jpg", _suite.ImagePath);
    }
}
