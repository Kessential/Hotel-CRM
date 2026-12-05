using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Hand-written stand-in for the booking subsystem. Lets the ticket tests run without any class of
/// <c>Domain/Hotel</c>: an active stay is just a pair of customer Id and room Id.
/// </summary>
internal sealed class FakeStayLookup : IStayLookup
{
    private readonly HashSet<(int CustomerId, int RoomId)> _activeStays = new();
    private readonly Dictionary<int, StaySummary> _stays = new();

    /// <summary>The Ids of each <see cref="GetRoomNumbers"/> call, in order.</summary>
    public List<IReadOnlyCollection<int>> RoomNumberRequests { get; } = new();

    /// <summary>The Ids of each <see cref="GetStays"/> call, in order.</summary>
    public List<IReadOnlyCollection<int>> StayRequests { get; } = new();

    /// <summary>Declares that the customer is currently staying in the room.</summary>
    public void AddActiveStay(int customerId, int roomId)
    {
        _activeStays.Add((customerId, roomId));
    }

    /// <summary>Declares a booking as <see cref="GetStays"/> reports it.</summary>
    public void AddStay(StaySummary stay)
    {
        _stays[stay.BookingId] = stay;
    }

    public bool IsRoomInActiveStay(int customerId, int roomId)
    {
        return _activeStays.Contains((customerId, roomId));
    }

    public IReadOnlyDictionary<int, string> GetActiveRooms(int customerId)
    {
        return _activeStays
            .Where(stay => stay.CustomerId == customerId)
            .ToDictionary(stay => stay.RoomId, stay => GetRoomNumber(stay.RoomId));
    }

    public string GetRoomNumber(int roomId)
    {
        return roomId.ToString();
    }

    /// <summary>Every room exists in this fake: its number is its Id.</summary>
    public IReadOnlyDictionary<int, string> GetRoomNumbers(IReadOnlyCollection<int> roomIds)
    {
        RoomNumberRequests.Add(roomIds);
        return roomIds.Distinct().ToDictionary(id => id, GetRoomNumber);
    }

    /// <summary>The declared bookings among the Ids; others are left out, as the interface says.</summary>
    public IReadOnlyDictionary<int, StaySummary> GetStays(IReadOnlyCollection<int> bookingIds)
    {
        StayRequests.Add(bookingIds);
        return bookingIds.Where(_stays.ContainsKey).Distinct().ToDictionary(id => id, id => _stays[id]);
    }
}
