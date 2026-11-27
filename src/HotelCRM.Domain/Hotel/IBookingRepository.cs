namespace HotelCRM.Domain.Hotel;

/// <summary>Storage of bookings (table <c>bookings</c>). Reads only the rows a use case needs.</summary>
public interface IBookingRepository
{
    /// <summary>The booking with this Id.</summary>
    /// <exception cref="Common.BusinessRuleException">There is no such booking (for example an old link).</exception>
    Booking GetRequired(int bookingId);

    /// <summary>Q8: bookings of the room that still hold it (Reserved or CheckedIn), for <see cref="Room.EnsureAvailable"/>.</summary>
    IReadOnlyList<Booking> GetBlockingBookings(int roomId);

    /// <summary>Id for a new booking.</summary>
    int NextId();

    /// <summary>Inserts a new booking or writes back a changed one.</summary>
    void Save(Booking booking);
}
