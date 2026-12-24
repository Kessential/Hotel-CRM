using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;

namespace HotelCRM.Tests.Fakes;

/// <summary>Booking rows kept in memory, for the questions <c>CustomerService</c> asks.</summary>
internal sealed class FakeBookingRepository : IBookingRepository
{
    public List<BookingRow> Rows { get; } = new();

    public IReadOnlyList<BookingRow> GetHomeBookings(DateTime today)
    {
        return Rows.Where(row => row.Status == BookingStatus.CheckedIn
                || (row.Status == BookingStatus.Reserved && row.CheckInDate.Date <= today.Date
                    && row.CheckOutDate.Date > today.Date))
            .OrderBy(row => row.RoomNumber).ThenBy(row => row.Id).ToList();
    }

    public bool HasAnyForCustomer(int customerId)
    {
        return Rows.Any(row => row.CustomerId == customerId);
    }

    public BookingRow? FindRow(int id)
    {
        return Rows.FirstOrDefault(row => row.Id == id);
    }

    public IReadOnlyList<BookingRow> GetByCustomer(int customerId)
    {
        return Rows.Where(row => row.CustomerId == customerId).ToList();
    }

    public IReadOnlyList<StaySummary> GetStaySummaries(IReadOnlyCollection<int> bookingIds)
    {
        throw new NotSupportedException();
    }

    public Booking? FindById(int id)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<Booking> FindForDates(DateTime checkInDate, DateTime checkOutDate, int? roomId)
    {
        throw new NotSupportedException();
    }

    public PagedResult<BookingRow> SearchPage(BookingFilter filter, PageRequest page)
    {
        throw new NotSupportedException();
    }

    public int Add(Booking booking)
    {
        throw new NotSupportedException();
    }

    public void Update(Booking booking)
    {
        throw new NotSupportedException();
    }
}
