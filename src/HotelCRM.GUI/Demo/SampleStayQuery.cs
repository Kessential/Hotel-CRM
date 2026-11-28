using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Hotel.Queries;
using HotelCRM.Domain.Paging;
using HotelCRM.GUI.Ui;

namespace HotelCRM.GUI.Demo;

/// <summary>TEMPORARY <see cref="IStayQuery"/> over <see cref="SampleHotelData"/>; replaced by the SQLite query.</summary>
public sealed class SampleStayQuery : IStayQuery
{
    /// <summary>Sort keys the list accepts; any other key gives newest check-in first (same rule as the SQL version).</summary>
    private static readonly Dictionary<string, Func<StayListRow, IComparable>> SortKeys = new()
    {
        ["code"] = row => row.BookingId,
        ["customer"] = row => row.CustomerName,
        ["room"] = row => row.RoomNumber,
        ["checkin"] = row => row.CheckInDate,
        ["checkout"] = row => row.CheckOutDate,
        ["nights"] = row => row.Nights,
        ["total"] = row => row.TotalAmount,
        ["status"] = row => (int)row.Status,
    };

    private readonly SampleHotelData _data;

    /// <summary>Reads from the shared sample store.</summary>
    public SampleStayQuery(SampleHotelData data)
    {
        _data = data;
    }

    /// <inheritdoc />
    public PagedResult<StayListRow> Search(StaySearch search, PageRequest page)
    {
        lock (_data.Sync)
        {
            string keyword = search.Keyword?.Trim() ?? string.Empty;
            List<StayListRow> rows = AllStays()
                .Where(row => keyword.Length == 0
                    || Fmt.BookingCode(row.BookingId).Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || row.CustomerName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || row.RoomNumber.Contains(keyword, StringComparison.Ordinal))
                .Where(row => search.Status is null || row.Status == search.Status)
                .ToList();

            IEnumerable<StayListRow> sorted = page.Sort is { } sort && SortKeys.TryGetValue(sort, out var key)
                ? (page.Descending ? rows.OrderByDescending(key) : rows.OrderBy(key))
                : rows.OrderByDescending(row => row.CheckInDate);
            return new PagedResult<StayListRow>(sorted.Skip(page.Skip).Take(page.Size).ToList(), rows.Count, page);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<RoomTypeRow> GetRoomTypes()
    {
        lock (_data.Sync)
        {
            return _data.Rooms
                .GroupBy(r => r.RoomType)
                .OrderBy(g => g.Key.PricePerNight)
                .Select(g => new RoomTypeRow(g.Key.Id, g.Key.Name, g.Key.PricePerNight, g.Key.Capacity, g.Count(),
                    g.Count(r => _data.Bookings.Any(b => b.RoomId == r.Id && b.Status == BookingStatus.CheckedIn)),
                    g.Key.ImagePath))
                .ToList();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<RoomRow> GetRooms(int roomTypeId, DateTime today)
    {
        lock (_data.Sync)
        {
            return _data.Rooms
                .Where(r => r.RoomType.Id == roomTypeId)
                .OrderBy(r => r.Number)
                .Select(r =>
                {
                    Booking? inHouse = _data.Bookings.FirstOrDefault(b => b.RoomId == r.Id && b.Status == BookingStatus.CheckedIn);
                    Booking? arriving = _data.Bookings.FirstOrDefault(b =>
                        b.RoomId == r.Id && b.Status == BookingStatus.Reserved && b.CheckInDate == today.Date);
                    (RoomTodayState state, Booking? b) = inHouse is not null ? (RoomTodayState.Occupied, inHouse)
                        : arriving is not null ? (RoomTodayState.ArrivingToday, arriving)
                        : (RoomTodayState.Free, null);
                    return new RoomRow(r.Id, r.Number, r.Floor, state,
                        b is null ? null : _data.Customers.First(c => c.Id == b.CustomerId).FullName);
                })
                .ToList();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<StayListRow> GetUpcomingStays(int roomTypeId, DateTime today)
    {
        lock (_data.Sync)
        {
            HashSet<string> numbers = _data.Rooms.Where(r => r.RoomType.Id == roomTypeId).Select(r => r.Number).ToHashSet();
            return AllStays()
                .Where(s => numbers.Contains(s.RoomNumber) && s.Status != BookingStatus.Cancelled && s.CheckOutDate >= today.Date)
                .OrderBy(s => s.CheckInDate)
                .ToList();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<RoomOption> GetRoomOptions()
    {
        lock (_data.Sync)
        {
            return _data.Rooms
                .OrderBy(r => r.RoomType.PricePerNight).ThenBy(r => r.Number)
                .Select(r => new RoomOption(r.Id, r.Number, r.RoomType.Name, r.RoomType.PricePerNight))
                .ToList();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerOption> GetCustomerOptions()
    {
        lock (_data.Sync)
        {
            return _data.Customers
                .OrderBy(c => c.FullName)
                .Select(c => new CustomerOption(c.Id, c.FullName, c.Phone))
                .ToList();
        }
    }

    /// <summary>Every booking joined with its room and customer; callers hold the lock.</summary>
    private IEnumerable<StayListRow> AllStays()
    {
        return _data.Bookings
            .Join(_data.Rooms, b => b.RoomId, r => r.Id, (b, r) => (b, r))
            .Join(_data.Customers, x => x.b.CustomerId, c => c.Id, (x, c) => new StayListRow(
                x.b.Id, c.Id, c.FullName, x.r.Number, x.r.RoomType.Name, x.b.CheckInDate, x.b.CheckOutDate,
                x.b.Nights, x.b.RatePerNight, x.b.TotalAmount, x.b.Status));
    }
}
