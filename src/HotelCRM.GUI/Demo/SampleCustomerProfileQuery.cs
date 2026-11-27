using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Paging;

namespace HotelCRM.GUI.Demo;

/// <summary>TEMPORARY <see cref="ICustomerProfileQuery"/> over <see cref="SampleHotelData"/>; replaced by the SQLite query.</summary>
public sealed class SampleCustomerProfileQuery : ICustomerProfileQuery
{
    /// <summary>Sort keys the list accepts; any other key falls back to "id" (same rule as the SQL version).</summary>
    private static readonly Dictionary<string, Func<CustomerListRow, IComparable>> SortKeys = new()
    {
        ["id"] = row => row.Id,
        ["name"] = row => row.FullName,
        ["tier"] = row => MembershipTier.FromName(row.TierName).MinPoints,
        ["stays"] = row => row.StayCount,
        ["spend"] = row => row.TotalSpent,
        ["balance"] = row => row.PointBalance,
    };

    private readonly SampleHotelData _data;

    /// <summary>Reads from the shared sample store.</summary>
    public SampleCustomerProfileQuery(SampleHotelData data)
    {
        _data = data;
    }

    /// <inheritdoc />
    public PagedResult<CustomerListRow> Search(CustomerSearch search, PageRequest page)
    {
        lock (_data.Sync)
        {
            string keyword = search.Keyword?.Trim() ?? string.Empty;
            List<CustomerListRow> rows = _data.Customers
                .Select(ToListRow)
                .Where(row => keyword.Length == 0
                    || row.FullName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || row.Phone.Contains(keyword, StringComparison.Ordinal)
                    || row.Email.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .Where(row => string.IsNullOrEmpty(search.TierName) || row.TierName == search.TierName)
                .Where(row => !search.ConsentOnly || row.MarketingConsent)
                .ToList();

            Func<CustomerListRow, IComparable> key = SortKeys.GetValueOrDefault(page.Sort ?? "id", SortKeys["id"]);
            IEnumerable<CustomerListRow> sorted = page.Descending ? rows.OrderByDescending(key) : rows.OrderBy(key);
            return new PagedResult<CustomerListRow>(sorted.Skip(page.Skip).Take(page.Size).ToList(), rows.Count, page);
        }
    }

    /// <inheritdoc />
    public CustomerProfile? FindProfile(int customerId)
    {
        lock (_data.Sync)
        {
            Customer? c = _data.Customers.FirstOrDefault(x => x.Id == customerId);
            if (c is null)
            {
                return null;
            }

            CustomerListRow totals = ToListRow(c);
            return new CustomerProfile(
                c.Id, c.FullName, c.Phone, c.Email, c.IdentityNumber, c.Nationality, c.DateOfBirth,
                c.MarketingConsent, c.Notes, c.Tier.Name, totals.StayCount, totals.TotalSpent,
                c.LifetimePoints, totals.PointBalance);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerStayRow> GetStays(int customerId)
    {
        lock (_data.Sync)
        {
            return _data.Bookings
                .Where(b => b.CustomerId == customerId)
                .Join(_data.Rooms, b => b.RoomId, r => r.Id, (b, r) => new CustomerStayRow(
                    b.Id, r.Number, r.RoomType.Name, b.CheckInDate, b.CheckOutDate, b.Nights, b.RatePerNight, b.TotalAmount, b.Status))
                .OrderByDescending(s => s.CheckInDate)
                .ToList();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerInteractionRow> GetInteractions(int customerId)
    {
        lock (_data.Sync)
        {
            return _data.Interactions
                .Where(i => i.CustomerId == customerId)
                .OrderByDescending(i => i.At)
                .Select(i => new CustomerInteractionRow(i.At, i.Channel, i.Summary, i.Employee))
                .ToList();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<PointLedgerRow> GetPointLedger(int customerId)
    {
        lock (_data.Sync)
        {
            int balance = 0;
            List<PointLedgerRow> lines = new();
            foreach (var line in _data.Ledger.Where(l => l.CustomerId == customerId).OrderBy(l => l.At))
            {
                balance += line.Points;
                lines.Add(new PointLedgerRow(line.At, line.Reason, line.Points, balance, line.Reference));
            }

            lines.Reverse();
            return lines;
        }
    }

    private CustomerListRow ToListRow(Customer c)
    {
        List<Booking> done = _data.Bookings.Where(b => b.CustomerId == c.Id && b.Status == BookingStatus.CheckedOut).ToList();
        int balance = _data.Ledger.Where(l => l.CustomerId == c.Id).Sum(l => l.Points);
        return new CustomerListRow(c.Id, c.FullName, c.Phone, c.Email, c.Tier.Name, c.MarketingConsent,
            done.Count, done.Sum(b => b.TotalAmount), balance);
    }
}
