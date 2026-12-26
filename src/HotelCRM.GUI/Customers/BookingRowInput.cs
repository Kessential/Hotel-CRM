namespace HotelCRM.GUI.Customers;

/// <summary>Booking selected on the room map or in the stay list.</summary>
public sealed class BookingRowInput
{
    /// <summary>Null when the form did not supply a booking ID.</summary>
    public int? BookingId { get; set; }
}
