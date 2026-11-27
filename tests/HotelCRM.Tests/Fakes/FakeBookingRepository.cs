using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;

namespace HotelCRM.Tests.Fakes;

/// <summary>Bookings kept in a list; counts saves so a test can check that a refused action saved nothing.</summary>
internal sealed class FakeBookingRepository : IBookingRepository
{
    public List<Booking> Items { get; } = new();

    public int SaveCount { get; private set; }

    public Booking GetRequired(int bookingId)
    {
        return Items.FirstOrDefault(b => b.Id == bookingId)
            ?? throw new BusinessRuleException($"Booking {bookingId} does not exist.");
    }

    public IReadOnlyList<Booking> GetBlockingBookings(int roomId)
    {
        return Items.Where(b => b.RoomId == roomId && b.BlocksRoom).ToList();
    }

    public int NextId()
    {
        return Items.Count == 0 ? 1 : Items.Max(b => b.Id) + 1;
    }

    public void Save(Booking booking)
    {
        SaveCount++;
        if (!Items.Contains(booking))
        {
            Items.Add(booking);
        }
    }
}
