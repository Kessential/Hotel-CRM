using System.ComponentModel.DataAnnotations;

namespace HotelCRM.GUI.Inputs;

/// <summary>
/// Fields of the booking form on frm203 (BM5). The form binds to this class, not to <c>Booking</c>, so the
/// entity keeps its private setters (C7 #9). These checks are the first layer; <c>Booking</c> and
/// <c>Room</c> check again (date order, free room) and their message is shown in the same form.
/// </summary>
public sealed class BookingInput
{
    /// <summary>Guest.</summary>
    [Required(ErrorMessage = "Chọn khách.")]
    public int? CustomerId { get; set; }

    /// <summary>Room to book.</summary>
    [Required(ErrorMessage = "Chọn phòng.")]
    public int? RoomId { get; set; }

    /// <summary>Arrival day.</summary>
    [Required(ErrorMessage = "Nhập ngày nhận phòng.")]
    [DataType(DataType.Date)]
    public DateTime? CheckInDate { get; set; }

    /// <summary>Departure day; the Domain checks it is after the arrival day.</summary>
    [Required(ErrorMessage = "Nhập ngày trả phòng.")]
    [DataType(DataType.Date)]
    public DateTime? CheckOutDate { get; set; }
}
