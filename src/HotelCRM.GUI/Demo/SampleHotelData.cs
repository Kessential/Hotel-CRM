using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Loyalty;
using HotelCRM.GUI.Ui;

namespace HotelCRM.GUI.Demo;

/// <summary>
/// TEMPORARY in-memory store behind the sample repositories and queries of TV2's pages, until the SQLite
/// tables exist (P2, from 1/12). One store is shared, so a check-out on frm203 shows up on frm201.
/// Everything is built through the public Domain API (constructors, CheckIn, CheckOut, Cancel, EarnPoints),
/// so the sample obeys Q7, Q8 and Q9. Delete the Demo folder and its lines in Program.cs afterwards.
/// </summary>
public sealed class SampleHotelData
{
    /// <summary>Employee written as creator of the sample bookings (until login exists).</summary>
    public const int DemoEmployeeId = 1;

    /// <summary>Guards the lists: the web server may run two requests at the same time.</summary>
    public object Sync { get; } = new();

    /// <summary>Customers; tiers and lifetime points are already earned from the ledger below.</summary>
    public List<Customer> Customers { get; } = new();

    /// <summary>Rooms, each linked to its room type.</summary>
    public List<Room> Rooms { get; } = new();

    /// <summary>Bookings in every status.</summary>
    public List<Booking> Bookings { get; } = new();

    /// <summary>Point ledger lines; <c>Reference</c> is the booking, ticket or redemption code shown on screen.</summary>
    public List<(int CustomerId, DateTime At, PointReason Reason, int Points, string Reference)> Ledger { get; } = new();

    /// <summary>Reward catalogue.</summary>
    public List<Reward> Rewards { get; } = new();

    /// <summary>Reward redemptions, completed or cancelled.</summary>
    public List<RewardRedemption> Redemptions { get; } = new();

    /// <summary>Care campaigns with their targets and answers.</summary>
    public List<Campaign> Campaigns { get; } = new();

    /// <summary>Interactions: customer, time, channel, summary, employee name (null for the system).</summary>
    public List<(int CustomerId, DateTime At, ContactChannel Channel, string Summary, string? Employee)> Interactions { get; } = new();

    /// <summary>Builds 14 customers, 15 rooms, 28 bookings, their ledger and a few interactions.</summary>
    public SampleHotelData()
    {
        AddCustomers();
        AddRooms();
        AddBookings();
        AddInteractions();
        AddCampaigns();
        AddRewards();
        BuildLedger(
        [
            (2, new DateTime(2026, 10, 3), PointReason.Goodwill, 50, "YC-1008"),
            (6, new DateTime(2026, 11, 2), PointReason.Goodwill, 50, "YC-1015"),
        ]);
    }

    private void AddCustomers()
    {
        const string vn = Customer.VietnameseNationality;
        DateTime registered = new(2024, 1, 2);
        (int, string, string, string, string, string, DateTime?, bool, string)[] rows =
        [
            (1, "Nguyễn Thị Lan", "0903112233", "lan.nguyen@gmail.com", "001190012345", vn, new(1990, 12, 4), true, "Thích phòng tầng cao, yên tĩnh."),
            (2, "Trần Minh Đức", "0912345678", "duc.tran@outlook.com", "079085004321", vn, new(1985, 3, 18), true, ""),
            (3, "Lê Hoàng Anh", "0987654321", "hoanganh.le@yahoo.com", "031092007788", vn, new(1992, 7, 9), false, ""),
            (4, "Phạm Thu Hà", "0934567890", "thuha.pham@gmail.com", "001188003456", vn, new(1988, 12, 21), true, "Khách doanh nghiệp, thường đặt Suite."),
            (5, "Võ Quốc Bảo", "0978123456", "bao.vo@gmail.com", "048087009911", vn, new(1987, 5, 30), true, ""),
            (6, "Đặng Mai Phương", "0965432109", "phuong.dang@gmail.com", "036195001122", vn, new(1995, 1, 15), true, "Dị ứng hải sản."),
            (7, "James Carter", "0909876543", "james.carter@mail.com", "C4829175", "Hoa Kỳ", new(1979, 9, 2), true, "Cần hoá đơn tiếng Anh."),
            (8, "Bùi Thanh Tùng", "0941223344", "tung.bui@gmail.com", "025091006655", vn, null, false, ""),
            (9, "Hoàng Ngọc Trâm", "0923334455", "tram.hoang@gmail.com", "001197004488", vn, new(1997, 12, 11), true, ""),
            (10, "Kim Soo-jin", "0905556677", "soojin.kim@mail.com", "M7731904", "Hàn Quốc", new(1993, 4, 26), true, ""),
            (11, "Ngô Văn Hải", "0916667788", "hai.ngo@gmail.com", "040083002233", vn, new(1983, 8, 8), true, ""),
            (12, "Trịnh Bảo Ngọc", "0937778899", "ngoc.trinh@gmail.com", "001199005566", vn, new(1999, 2, 14), true, ""),
            (13, "Đỗ Gia Huy", "0948889900", "huy.do@gmail.com", "079094003377", vn, new(1994, 11, 3), false, ""),
            (14, "Lý Thanh Thảo", "0959990011", "thao.ly@gmail.com", "001196008899", vn, new(1996, 6, 19), true, ""),
        ];

        foreach ((int id, string name, string phone, string email, string identity, string nationality, DateTime? dob, bool consent, string notes) in rows)
        {
            Customers.Add(new Customer(id, name, phone, email, identity, nationality, dob, consent, notes, registered));
        }
    }

    private void AddRooms()
    {
        (RoomType Type, string[] Numbers)[] types =
        [
            (new RoomType(1, "Standard", 900_000m, 2), ["208", "209", "210"]),
            (new RoomType(2, "Superior", 1_200_000m, 2), ["305", "306", "310", "311"]),
            (new RoomType(3, "Deluxe", 1_800_000m, 3), ["512", "514", "515", "516"]),
            (new RoomType(4, "Suite", 4_500_000m, 4), ["601", "602"]),
        ];

        foreach ((RoomType type, string[] numbers) in types)
        {
            type.ChangeImage($"/img/rooms/{type.Name.ToLowerInvariant()}.jpg");
            foreach (string number in numbers)
            {
                Rooms.Add(new Room(Rooms.Count + 1, number, int.Parse(number[..^2]), type));
            }
        }
    }

    private void AddBookings()
    {
        // (booking, customer, room, check-in, nights, final status)
        (int, int, string, DateTime, int, BookingStatus)[] rows =
        [
            (401, 1, "512", new(2025, 6, 10), 3, BookingStatus.CheckedOut),
            (433, 1, "514", new(2026, 2, 14), 2, BookingStatus.CheckedOut),
            (488, 1, "601", new(2026, 12, 20), 3, BookingStatus.Reserved),
            (405, 2, "305", new(2025, 8, 1), 4, BookingStatus.CheckedOut),
            (447, 2, "601", new(2026, 4, 3), 5, BookingStatus.CheckedOut),
            (472, 2, "602", new(2026, 9, 25), 6, BookingStatus.CheckedOut),
            (495, 2, "512", new(2026, 11, 26), 4, BookingStatus.CheckedIn),
            (410, 3, "208", new(2025, 10, 5), 2, BookingStatus.CheckedOut),
            (498, 3, "208", new(2026, 11, 28), 2, BookingStatus.Reserved),
            (402, 4, "601", new(2025, 3, 8), 6, BookingStatus.CheckedOut),
            (421, 4, "602", new(2025, 11, 20), 7, BookingStatus.CheckedOut),
            (455, 4, "601", new(2026, 5, 2), 8, BookingStatus.CheckedOut),
            (478, 4, "602", new(2026, 10, 12), 9, BookingStatus.CheckedOut),
            (412, 5, "310", new(2025, 12, 1), 3, BookingStatus.CheckedOut),
            (469, 5, "311", new(2026, 8, 15), 2, BookingStatus.Cancelled),
            (430, 6, "515", new(2026, 1, 20), 3, BookingStatus.CheckedOut),
            (466, 6, "516", new(2026, 10, 28), 2, BookingStatus.CheckedOut),
            (440, 7, "602", new(2026, 3, 5), 4, BookingStatus.CheckedOut),
            (481, 7, "601", new(2026, 11, 1), 5, BookingStatus.CheckedOut),
            (450, 9, "305", new(2026, 6, 6), 3, BookingStatus.CheckedOut),
            (492, 9, "306", new(2026, 12, 2), 2, BookingStatus.Reserved),
            (459, 10, "512", new(2026, 7, 18), 4, BookingStatus.CheckedOut),
            (436, 11, "208", new(2026, 3, 22), 2, BookingStatus.CheckedOut),
            (475, 11, "209", new(2026, 10, 9), 1, BookingStatus.CheckedOut),
            (499, 11, "310", new(2026, 11, 30), 2, BookingStatus.Reserved),
            (484, 12, "310", new(2026, 11, 15), 2, BookingStatus.CheckedOut),
            (463, 13, "209", new(2026, 9, 1), 2, BookingStatus.CheckedOut),
            (497, 14, "515", new(2026, 11, 27), 3, BookingStatus.CheckedIn),
        ];

        foreach ((int id, int customer, string number, DateTime checkIn, int nights, BookingStatus status) in rows)
        {
            Room room = Rooms.First(r => r.Number == number);
            Booking booking = new(id, customer, room, checkIn, checkIn.AddDays(nights), DemoEmployeeId, checkIn.AddDays(-7));
            if (status is BookingStatus.CheckedIn or BookingStatus.CheckedOut)
            {
                booking.CheckIn(checkIn.AddHours(14));
            }

            if (status == BookingStatus.CheckedOut)
            {
                booking.CheckOut(booking.CheckOutDate.AddHours(12));
            }

            if (status == BookingStatus.Cancelled)
            {
                booking.Cancel();
            }

            Bookings.Add(booking);
        }
    }

    private void AddInteractions()
    {
        Interactions.AddRange(
        [
            (1, new DateTime(2026, 2, 16, 10, 5, 0), ContactChannel.FrontDesk, "Trả phòng ĐP0433, khách khen dịch vụ dọn phòng.", "Phạm Văn Nam"),
            (1, new DateTime(2026, 11, 20, 15, 30, 0), ContactChannel.Phone, "Gọi xác nhận đặt Suite dịp Giáng sinh.", "Lê Thị Hồng"),
            (2, new DateTime(2026, 10, 1, 9, 12, 0), ContactChannel.System, "Phiếu YC-1008 chuyển sang Đã đóng.", null),
            (2, new DateTime(2026, 10, 3, 8, 0, 0), ContactChannel.System, "Cộng 50 điểm thiện chí từ phiếu YC-1008.", null),
            (2, new DateTime(2026, 11, 26, 14, 20, 0), ContactChannel.FrontDesk, "Nhận phòng ĐP0495, nâng cấp view hồ bơi.", "Phạm Văn Nam"),
            (4, new DateTime(2026, 10, 21, 11, 0, 0), ContactChannel.Email, "Gửi báo giá phòng hội nghị quý 1/2027.", "Trần Quốc Việt"),
            (5, new DateTime(2026, 8, 14, 16, 45, 0), ContactChannel.Phone, "Khách hủy đặt phòng ĐP0469 vì đổi lịch công tác.", "Lê Thị Hồng"),
            (6, new DateTime(2026, 11, 2, 9, 30, 0), ContactChannel.System, "Phiếu YC-1015 chuyển sang Đã đóng.", null),
            (7, new DateTime(2026, 11, 6, 12, 10, 0), ContactChannel.Email, "Gửi hoá đơn tiếng Anh cho ĐP0481.", "Trần Quốc Việt"),
            (9, new DateTime(2026, 11, 25, 10, 0, 0), ContactChannel.Phone, "Tư vấn gói sinh nhật tháng 12.", "Lê Thị Hồng"),
        ]);
    }

    /// <summary>Four campaigns built through the Domain API, so Q11 holds (consent, no duplicate target, answers before the end).</summary>
    private void AddCampaigns()
    {
        // (id, name, segment, start, end, targets as (customer, answer or null))
        (int, string, string, DateTime, DateTime, (int, CampaignResponse?)[])[] rows =
        [
            (1, "Chúc mừng sinh nhật tháng 12", "BIRTHDAY", new(2026, 12, 1), new(2026, 12, 31),
                [(1, CampaignResponse.Interested), (4, null), (9, CampaignResponse.Booked)]),
            (2, "Tri ân khách lâu năm mùa thu", "LAPSED", new(2026, 10, 15), new(2026, 11, 30),
                [(6, null), (7, CampaignResponse.Booked), (14, CampaignResponse.Interested), (12, CampaignResponse.Declined)]),
            (3, "Ưu đãi riêng hạng VIP", "VIP", new(2026, 9, 1), new(2026, 10, 31),
                [(4, CampaignResponse.Booked)]),
            (4, "Mời quay lại – giảm 20% phòng Superior", "LAPSED", new(2026, 8, 1), new(2026, 9, 30),
                [(5, CampaignResponse.Declined), (10, CampaignResponse.Interested), (11, CampaignResponse.Booked), (2, null), (1, null)]),
        ];

        foreach ((int id, string name, string segment, DateTime start, DateTime end, (int, CampaignResponse?)[] targets) in rows)
        {
            DateTime created = start.AddDays(-5);
            Campaign campaign = new(id, name, segment, "Ưu đãi theo chương trình", start, end, DemoEmployeeId, created);
            foreach ((int customerId, CampaignResponse? answer) in targets)
            {
                campaign.AddTarget(customerId, marketingConsent: true, hasOpenComplaint: false, ContactChannel.Email, created);
                if (answer is { } response)
                {
                    campaign.RecordResponse(customerId, response, DemoEmployeeId, start.AddDays(3));
                }
            }

            Campaigns.Add(campaign);
        }
    }

    /// <summary>Seven gifts; Q10 states shown on frm205: affordable, too few points, tier too low, out of stock, stopped.</summary>
    private void AddRewards()
    {
        Rewards.AddRange(
        [
            new Reward(1, "Bữa sáng buffet cho 2 người", 300, new StandardTier(), 50, true),
            new Reward(2, "Nâng hạng phòng 1 đêm", 1200, new SilverTier(), 20, true),
            new Reward(3, "Voucher spa 60 phút", 1500, new SilverTier(), 15, true),
            new Reward(4, "1 đêm phòng Deluxe miễn phí", 3000, new GoldTier(), 8, true),
            new Reward(5, "Đưa đón sân bay", 800, new StandardTier(), 0, true),
            new Reward(6, "Tiệc tối riêng tại nhà hàng", 6000, new VipTier(), 3, true),
            new Reward(7, "Giảm 10% hoá đơn nhà hàng", 200, new StandardTier(), 100, false),
        ]);
        string[] pictures = ["breakfast-buffet", "room-upgrade", "spa", "deluxe-night", "airport-transfer", "private-dinner", "restaurant-discount"];
        for (int i = 0; i < pictures.Length; i++)
        {
            Rewards[i].ChangeImage($"/img/rewards/{pictures[i]}.jpg");
        }
    }

    /// <summary>
    /// Past redemptions, made through <see cref="Reward.Redeem"/> once the stays that paid for them are in the
    /// ledger. Called from <see cref="BuildLedger"/> at their date, with the balance the customer had then.
    /// </summary>
    private static readonly (int Id, int CustomerId, int RewardId, DateTime At)[] PastRedemptions =
    [
        (2, 9, 1, new DateTime(2026, 8, 8)),
        (3, 4, 4, new DateTime(2026, 9, 14)),
        (4, 2, 2, new DateTime(2026, 10, 20)),
    ];

    /// <summary>
    /// Writes the ledger in date order. A stay earns its points at check-out with the tier the customer has at
    /// that moment (Q9), so an early stay can lift the tier that later stays earn with.
    /// </summary>
    private void BuildLedger((int CustomerId, DateTime At, PointReason Reason, int Points, string Reference)[] others)
    {
        // Each event: a checked-out stay (Amount), a fixed line (Points), or a past redemption (Redemption).
        var events = Bookings
            .Where(b => b.Status == BookingStatus.CheckedOut)
            .Select(b => (b.CustomerId, At: b.CheckOutDate, Reason: PointReason.Stay, Points: 0,
                Reference: Fmt.BookingCode(b.Id), Amount: b.TotalAmount, Redemption: ((int Id, int RewardId)?)null))
            .Concat(others.Select(o => (o.CustomerId, o.At, o.Reason, o.Points, o.Reference, Amount: 0m,
                Redemption: ((int Id, int RewardId)?)null)))
            .Concat(PastRedemptions.Select(r => (r.CustomerId, r.At, Reason: PointReason.Redemption, Points: 0,
                Reference: Fmt.RedemptionCode(r.Id), Amount: 0m, Redemption: ((int Id, int RewardId)?)(r.Id, r.RewardId))))
            .OrderBy(e => e.At);

        foreach (var e in events)
        {
            Customer customer = Customers.First(c => c.Id == e.CustomerId);
            int points = e.Points;
            if (e.Reason == PointReason.Stay)
            {
                points = customer.Tier.PointsFor(e.Amount);
            }
            else if (e.Redemption is (int redemptionId, int rewardId))
            {
                int balance = Ledger.Where(l => l.CustomerId == customer.Id).Sum(l => l.Points);
                RewardRedemption redemption = Rewards.First(r => r.Id == rewardId)
                    .Redeem(redemptionId, customer.Id, customer.Tier, balance, DemoEmployeeId, e.At);
                Redemptions.Add(redemption);
                points = -redemption.PointsSpent;
            }

            if (points > 0)
            {
                customer.EarnPoints(points);
            }

            Ledger.Add((e.CustomerId, e.At, e.Reason, points, e.Reference));
        }
    }
}
