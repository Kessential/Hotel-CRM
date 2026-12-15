using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// The hand-calculated data set of <c>10-kiem-thu.md</c> section 5.2 (R5), extended in section 5.5 with ledger
/// lines and campaigns for R3 and R4 (TV2). Built on an empty database (schema only), so no seed row changes
/// the totals. Deluxe went from 1,200,000 to 1,500,000 between B1 and B2; today's price is 1,500,000.
/// </summary>
internal static class CustomerReportTestData
{
    /// <summary>A temporary database with the schema and this data set only.</summary>
    public static TestDatabase Create()
    {
        var database = new TestDatabase(TestDatabase.ScriptPath("schema.sql"));
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA foreign_keys = ON;
            INSERT INTO departments (Id, Code, Name) VALUES (1, 'FO', 'Lễ tân');
            INSERT INTO employees (Id, Username, PasswordHash, Salt, FullName, Phone, Email, Role, DepartmentId)
                VALUES (1, 'letan', 'x', 'x', 'Lễ Tân', '0900000001', 'letan@test.example', 'Receptionist', 1);
            INSERT INTO room_types (Id, Name, PricePerNight, Capacity) VALUES
                (1, 'Standard', 800000, 2), (2, 'Deluxe', 1500000, 2);
            INSERT INTO rooms (Id, Number, Floor, RoomTypeId) VALUES
                (1, '201', 2, 1), (2, '202', 2, 1), (3, '305', 3, 2), (4, '306', 3, 2);
            INSERT INTO customers (Id, FullName, Phone, Email, IdentityNumber, Nationality, Tier, CreatedAt) VALUES
                (1, 'Nguyễn Văn An', '0900000011', 'an@test.example', '001090000001', 'Việt Nam', 'Gold', '2026-09-01 08:00:00'),
                (2, 'Trần Thị Bình', '0900000012', 'binh@test.example', '001090000002', 'Việt Nam', 'Silver', '2026-09-01 08:00:00'),
                (3, 'Lê Minh Chi', '0900000013', 'chi@test.example', '001090000003', 'Việt Nam', 'Standard', '2026-09-01 08:00:00');
            -- B1-B6 of 5.2.
            INSERT INTO bookings (Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status, CreatedById,
                                  CreatedAt, CheckedInAt, CheckedOutAt) VALUES
                (1, 1, 3, '2026-10-01', '2026-10-04', 1200000, 'CheckedOut', 1, '2026-09-20 08:00:00', '2026-10-01 14:00:00', '2026-10-04 11:00:00'),
                (2, 1, 4, '2026-11-10', '2026-11-12', 1500000, 'CheckedOut', 1, '2026-11-01 08:00:00', '2026-11-10 14:00:00', '2026-11-12 11:00:00'),
                (3, 1, 3, '2026-10-20', '2026-10-22', 1200000, 'Cancelled', 1, '2026-10-05 08:00:00', NULL, NULL),
                (4, 2, 1, '2026-11-01', '2026-11-02', 800000, 'CheckedOut', 1, '2026-10-25 08:00:00', '2026-11-01 14:00:00', '2026-11-02 11:00:00'),
                (5, 2, 1, '2026-12-03', '2026-12-05', 800000, 'CheckedIn', 1, '2026-11-25 08:00:00', '2026-12-03 14:00:00', NULL),
                (6, 2, 2, '2026-11-20', '2026-11-21', 800000, 'CheckedOut', 1, '2026-11-10 08:00:00', '2026-11-20 14:00:00', '2026-11-21 11:00:00');
            INSERT INTO rewards (Id, Name, PointsCost, MinTier, Quantity, IsActive) VALUES
                (1, 'Voucher spa', 200, 'Standard', 10, 1), (2, 'Nước uống', 100, 'Standard', 10, 1);
            -- R1 An completed on 15/11; R2 Bình taken on 22/11 and cancelled on 23/11.
            INSERT INTO reward_redemptions (Id, CustomerId, RewardId, PointsSpent, RedeemedAt, Status, ProcessedById) VALUES
                (1, 1, 1, 200, '2026-11-15 10:00:00', 'Completed', 1),
                (2, 2, 2, 100, '2026-11-22 10:00:00', 'Cancelled', 1);
            INSERT INTO point_transactions (Id, CustomerId, Points, Reason, BookingId, TicketId, RedemptionId, CreatedAt) VALUES
                (1, 1, 360, 'Stay', 1, NULL, NULL, '2026-10-04 11:00:00'),
                (2, 1, 300, 'Stay', 2, NULL, NULL, '2026-11-12 11:00:00'),
                (3, 2, 80, 'Stay', 4, NULL, NULL, '2026-11-02 11:00:00'),
                (4, 2, 80, 'Stay', 6, NULL, NULL, '2026-11-21 11:00:00'),
                (5, 1, -200, 'Redemption', NULL, NULL, 1, '2026-11-15 10:00:00'),
                (6, 2, -100, 'Redemption', NULL, NULL, 2, '2026-11-22 10:00:00'),
                (7, 2, 100, 'Redemption', NULL, NULL, 2, '2026-11-23 09:00:00');
            -- C3 has no target: the report must still list it with zero rates.
            INSERT INTO campaigns (Id, Name, SegmentCode, Offer, StartDate, EndDate, CreatedById, CreatedAt) VALUES
                (1, 'Sinh nhật tháng 10', 'BIRTHDAY', 'Tặng bánh', '2026-10-01', '2026-10-31', 1, '2026-09-28 08:00:00'),
                (2, 'Tri ân VIP', 'VIP', 'Nâng hạng phòng', '2026-11-20', '2026-12-31', 1, '2026-11-18 08:00:00'),
                (3, 'Mời khách cũ', 'LAPSED', 'Bữa tối', '2026-12-01', '2026-12-15', 1, '2026-11-30 08:00:00');
            INSERT INTO campaign_targets (CampaignId, CustomerId, Channel, SentAt, Response, RespondedAt, RecordedById) VALUES
                (1, 1, 'Email', '2026-09-28 08:00:00', 'Booked', '2026-09-29 08:00:00', 1),
                (1, 2, 'Email', '2026-09-28 08:00:00', 'Interested', '2026-09-30 08:00:00', 1),
                (1, 3, 'Phone', '2026-09-28 08:00:00', NULL, NULL, NULL),
                (2, 1, 'Email', '2026-11-18 08:00:00', 'Declined', '2026-11-19 08:00:00', 1);
            """;
        command.ExecuteNonQuery();
        return database;
    }
}
