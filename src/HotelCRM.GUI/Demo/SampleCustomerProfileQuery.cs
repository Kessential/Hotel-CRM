using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;

namespace HotelCRM.GUI.Demo;

/// <summary>
/// TEMPORARY sample data for frm201 until the SQLite implementation of <see cref="ICustomerProfileQuery"/>
/// exists (P2, from 1/12). Customers are real <see cref="Customer"/> objects, so the sample obeys Q7
/// (identity documents) and the tiers come from <see cref="Customer.EarnPoints"/> (Q9).
/// Delete this file and its line in Program.cs when the SQLite query is registered.
/// </summary>
public sealed class SampleCustomerProfileQuery : ICustomerProfileQuery
{
    private static readonly DateTime RegisteredAt = new(2024, 1, 2);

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

    private readonly List<Customer> _customers = new();
    private readonly List<(int CustomerId, CustomerStayRow Stay)> _stays = new();
    private readonly List<(int CustomerId, CustomerInteractionRow Interaction)> _interactions = new();
    private readonly List<(int CustomerId, PointLedgerRow Line)> _ledger = new();

    /// <summary>Builds the sample: 14 customers with their stays, interactions and point ledger.</summary>
    public SampleCustomerProfileQuery()
    {
        AddCustomers();
        AddStays();
        AddInteractions();
        BuildLedger(
        [
            (2, new DateTime(2026, 10, 3), PointReason.Goodwill, 50, "YC-1008"),
            (2, new DateTime(2026, 10, 20), PointReason.Redemption, -1200, "DQ-0004"),
            (4, new DateTime(2026, 9, 14), PointReason.Redemption, -3000, "DQ-0003"),
            (6, new DateTime(2026, 11, 2), PointReason.Goodwill, 50, "YC-1015"),
            (9, new DateTime(2026, 8, 8), PointReason.Redemption, -300, "DQ-0002"),
        ]);
    }

    /// <inheritdoc />
    public PagedResult<CustomerListRow> Search(CustomerSearch search, PageRequest page)
    {
        string keyword = search.Keyword?.Trim() ?? string.Empty;
        List<CustomerListRow> rows = _customers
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

    /// <inheritdoc />
    public CustomerProfile? FindProfile(int customerId)
    {
        Customer? c = _customers.FirstOrDefault(x => x.Id == customerId);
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

    /// <inheritdoc />
    public IReadOnlyList<CustomerStayRow> GetStays(int customerId)
    {
        return _stays.Where(x => x.CustomerId == customerId).Select(x => x.Stay)
            .OrderByDescending(s => s.CheckInDate).ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerInteractionRow> GetInteractions(int customerId)
    {
        return _interactions.Where(x => x.CustomerId == customerId).Select(x => x.Interaction)
            .OrderByDescending(i => i.OccurredAt).ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<PointLedgerRow> GetPointLedger(int customerId)
    {
        return _ledger.Where(x => x.CustomerId == customerId).Select(x => x.Line)
            .OrderByDescending(l => l.CreatedAt).ToList();
    }

    private CustomerListRow ToListRow(Customer c)
    {
        List<CustomerStayRow> done = _stays
            .Where(x => x.CustomerId == c.Id && x.Stay.Status == BookingStatus.CheckedOut)
            .Select(x => x.Stay).ToList();
        int balance = _ledger.Where(x => x.CustomerId == c.Id).Sum(x => x.Line.Points);
        return new CustomerListRow(c.Id, c.FullName, c.Phone, c.Email, c.Tier.Name, c.MarketingConsent,
            done.Count, done.Sum(s => s.TotalAmount), balance);
    }

    private void AddCustomers()
    {
        const string vn = Customer.VietnameseNationality;
        AddCustomer(1, "Nguyễn Thị Lan", "0903112233", "lan.nguyen@gmail.com", "001190012345", vn, new(1990, 12, 4), true, "Thích phòng tầng cao, yên tĩnh.");
        AddCustomer(2, "Trần Minh Đức", "0912345678", "duc.tran@outlook.com", "079085004321", vn, new(1985, 3, 18), true, "");
        AddCustomer(3, "Lê Hoàng Anh", "0987654321", "hoanganh.le@yahoo.com", "031092007788", vn, new(1992, 7, 9), false, "");
        AddCustomer(4, "Phạm Thu Hà", "0934567890", "thuha.pham@gmail.com", "001188003456", vn, new(1988, 12, 21), true, "Khách doanh nghiệp, thường đặt Suite.");
        AddCustomer(5, "Võ Quốc Bảo", "0978123456", "bao.vo@gmail.com", "048087009911", vn, new(1987, 5, 30), true, "");
        AddCustomer(6, "Đặng Mai Phương", "0965432109", "phuong.dang@gmail.com", "036195001122", vn, new(1995, 1, 15), true, "Dị ứng hải sản.");
        AddCustomer(7, "James Carter", "0909876543", "james.carter@mail.com", "C4829175", "Hoa Kỳ", new(1979, 9, 2), true, "Cần hoá đơn tiếng Anh.");
        AddCustomer(8, "Bùi Thanh Tùng", "0941223344", "tung.bui@gmail.com", "025091006655", vn, null, false, "");
        AddCustomer(9, "Hoàng Ngọc Trâm", "0923334455", "tram.hoang@gmail.com", "001197004488", vn, new(1997, 12, 11), true, "");
        AddCustomer(10, "Kim Soo-jin", "0905556677", "soojin.kim@mail.com", "M7731904", "Hàn Quốc", new(1993, 4, 26), true, "");
        AddCustomer(11, "Ngô Văn Hải", "0916667788", "hai.ngo@gmail.com", "040083002233", vn, new(1983, 8, 8), true, "");
        AddCustomer(12, "Trịnh Bảo Ngọc", "0937778899", "ngoc.trinh@gmail.com", "001199005566", vn, new(1999, 2, 14), true, "");
        AddCustomer(13, "Đỗ Gia Huy", "0948889900", "huy.do@gmail.com", "079094003377", vn, new(1994, 11, 3), false, "");
        AddCustomer(14, "Lý Thanh Thảo", "0959990011", "thao.ly@gmail.com", "001196008899", vn, new(1996, 6, 19), true, "");
    }

    private void AddCustomer(int id, string name, string phone, string email, string identity,
        string nationality, DateTime? dateOfBirth, bool consent, string notes)
    {
        _customers.Add(new Customer(id, name, phone, email, identity, nationality, dateOfBirth, consent, notes, RegisteredAt));
    }

    private void AddStays()
    {
        // (booking, customer, room, type, rate, check-in, nights, status)
        (int, int, string, string, decimal, DateTime, int, BookingStatus)[] stays =
        [
            (401, 1, "512", "Deluxe", 1_800_000m, new(2025, 6, 10), 3, BookingStatus.CheckedOut),
            (433, 1, "514", "Deluxe", 1_800_000m, new(2026, 2, 14), 2, BookingStatus.CheckedOut),
            (488, 1, "601", "Suite", 4_500_000m, new(2026, 12, 20), 3, BookingStatus.Reserved),
            (405, 2, "305", "Superior", 1_200_000m, new(2025, 8, 1), 4, BookingStatus.CheckedOut),
            (447, 2, "601", "Suite", 4_500_000m, new(2026, 4, 3), 5, BookingStatus.CheckedOut),
            (472, 2, "602", "Suite", 4_500_000m, new(2026, 9, 25), 6, BookingStatus.CheckedOut),
            (495, 2, "512", "Deluxe", 1_800_000m, new(2026, 11, 26), 4, BookingStatus.CheckedIn),
            (410, 3, "208", "Standard", 900_000m, new(2025, 10, 5), 2, BookingStatus.CheckedOut),
            (402, 4, "601", "Suite", 4_500_000m, new(2025, 3, 8), 6, BookingStatus.CheckedOut),
            (421, 4, "602", "Suite", 4_500_000m, new(2025, 11, 20), 7, BookingStatus.CheckedOut),
            (455, 4, "601", "Suite", 4_500_000m, new(2026, 5, 2), 8, BookingStatus.CheckedOut),
            (478, 4, "602", "Suite", 4_500_000m, new(2026, 10, 12), 9, BookingStatus.CheckedOut),
            (412, 5, "310", "Superior", 1_200_000m, new(2025, 12, 1), 3, BookingStatus.CheckedOut),
            (469, 5, "311", "Superior", 1_200_000m, new(2026, 8, 15), 2, BookingStatus.Cancelled),
            (430, 6, "515", "Deluxe", 1_800_000m, new(2026, 1, 20), 3, BookingStatus.CheckedOut),
            (466, 6, "516", "Deluxe", 1_800_000m, new(2026, 10, 28), 2, BookingStatus.CheckedOut),
            (440, 7, "602", "Suite", 4_500_000m, new(2026, 3, 5), 4, BookingStatus.CheckedOut),
            (481, 7, "601", "Suite", 4_500_000m, new(2026, 11, 1), 5, BookingStatus.CheckedOut),
            (450, 9, "305", "Superior", 1_200_000m, new(2026, 6, 6), 3, BookingStatus.CheckedOut),
            (492, 9, "306", "Superior", 1_200_000m, new(2026, 12, 2), 2, BookingStatus.Reserved),
            (459, 10, "512", "Deluxe", 1_800_000m, new(2026, 7, 18), 4, BookingStatus.CheckedOut),
            (436, 11, "208", "Standard", 900_000m, new(2026, 3, 22), 2, BookingStatus.CheckedOut),
            (475, 11, "209", "Standard", 900_000m, new(2026, 10, 9), 1, BookingStatus.CheckedOut),
            (484, 12, "310", "Superior", 1_200_000m, new(2026, 11, 15), 2, BookingStatus.CheckedOut),
            (463, 13, "209", "Standard", 900_000m, new(2026, 9, 1), 2, BookingStatus.CheckedOut),
            (497, 14, "515", "Deluxe", 1_800_000m, new(2026, 11, 27), 3, BookingStatus.CheckedIn),
        ];

        foreach ((int booking, int customer, string room, string type, decimal rate, DateTime checkIn, int nights, BookingStatus status) in stays)
        {
            _stays.Add((customer, new CustomerStayRow(booking, room, type, checkIn, checkIn.AddDays(nights),
                nights, rate, nights * rate, status)));
        }
    }

    private void AddInteractions()
    {
        (int, DateTime, ContactChannel, string, string?)[] items =
        [
            (1, new(2026, 2, 16, 10, 5, 0), ContactChannel.FrontDesk, "Trả phòng ĐP0433, khách khen dịch vụ dọn phòng.", "Phạm Văn Nam"),
            (1, new(2026, 11, 20, 15, 30, 0), ContactChannel.Phone, "Gọi xác nhận đặt Suite dịp Giáng sinh.", "Lê Thị Hồng"),
            (2, new(2026, 10, 1, 9, 12, 0), ContactChannel.System, "Phiếu YC-1008 chuyển sang Đã đóng.", null),
            (2, new(2026, 10, 3, 8, 0, 0), ContactChannel.System, "Cộng 50 điểm thiện chí từ phiếu YC-1008.", null),
            (2, new(2026, 11, 26, 14, 20, 0), ContactChannel.FrontDesk, "Nhận phòng ĐP0495, nâng cấp view hồ bơi.", "Phạm Văn Nam"),
            (4, new(2026, 10, 21, 11, 0, 0), ContactChannel.Email, "Gửi báo giá phòng hội nghị quý 1/2027.", "Trần Quốc Việt"),
            (5, new(2026, 8, 14, 16, 45, 0), ContactChannel.Phone, "Khách hủy đặt phòng ĐP0469 vì đổi lịch công tác.", "Lê Thị Hồng"),
            (6, new(2026, 11, 2, 9, 30, 0), ContactChannel.System, "Phiếu YC-1015 chuyển sang Đã đóng.", null),
            (7, new(2026, 11, 6, 12, 10, 0), ContactChannel.Email, "Gửi hoá đơn tiếng Anh cho ĐP0481.", "Trần Quốc Việt"),
            (9, new(2026, 11, 25, 10, 0, 0), ContactChannel.Phone, "Tư vấn gói sinh nhật tháng 12.", "Lê Thị Hồng"),
        ];

        foreach ((int customer, DateTime at, ContactChannel channel, string summary, string? employee) in items)
        {
            _interactions.Add((customer, new CustomerInteractionRow(at, channel, summary, employee)));
        }
    }

    /// <summary>
    /// Writes the ledger in date order. A stay earns its points at check-out with the tier the customer has
    /// at that moment (Q9), so an early stay can lift the tier that later stays earn with.
    /// </summary>
    private void BuildLedger((int CustomerId, DateTime At, PointReason Reason, int Points, string Reference)[] others)
    {
        var events = _stays
            .Where(x => x.Stay.Status == BookingStatus.CheckedOut)
            .Select(x => (x.CustomerId, At: x.Stay.CheckOutDate, Reason: PointReason.Stay, Points: 0,
                Reference: $"ĐP{x.Stay.BookingId:0000}", Amount: x.Stay.TotalAmount))
            .Concat(others.Select(o => (o.CustomerId, o.At, o.Reason, o.Points, o.Reference, Amount: 0m)))
            .OrderBy(e => e.At);

        Dictionary<int, int> balances = new();
        foreach (var e in events)
        {
            Customer customer = _customers.First(c => c.Id == e.CustomerId);
            int points = e.Reason == PointReason.Stay ? customer.Tier.PointsFor(e.Amount) : e.Points;
            if (points > 0)
            {
                customer.EarnPoints(points);
            }

            int balance = balances.GetValueOrDefault(e.CustomerId) + points;
            balances[e.CustomerId] = balance;
            _ledger.Add((e.CustomerId, new PointLedgerRow(e.At, e.Reason, points, balance, e.Reference)));
        }
    }
}
