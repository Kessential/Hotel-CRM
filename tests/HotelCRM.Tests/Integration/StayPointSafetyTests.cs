using ClosedXML.Excel;
using HotelCRM.BLL.Reporting;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

// Seed VIP 1, rooms 502 and 504: one night at 5,000,000 VND earns 1,000 points each.
public class StayPointSafetyTests
{
    private static readonly DateTime Today = new(2026, 12, 22);

    [Fact]
    public void Book_SingleStayWorth2912086000Points_RejectsBeforeInsert()
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int before = new BookingRepository(work).GetByCustomer(1).Count;

        var error = Assert.Throws<BusinessRuleException>(
            () => service.Book(actor, 1, 19, Today, new DateTime(9999, 12, 30)));

        Assert.Contains("điểm", error.Message, StringComparison.OrdinalIgnoreCase);
        using UnitOfWork read = db.CreateUnitOfWork();
        Assert.Equal(before, new BookingRepository(read).GetByCustomer(1).Count);
    }

    [Fact]
    public void Book_Only999PointsLeft_RejectsOneNight()
    {
        using var db = new TestDatabase();
        SetRemainingPoints(db, 999);
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);

        Assert.Throws<BusinessRuleException>(() => service.Book(actor, 1, 19, Today, Today.AddDays(1)));
    }

    [Fact]
    public void CheckIn_AnotherStayConsumesCapacity_LeavesReservationCancellable()
    {
        using var db = new TestDatabase();
        SetRemainingPoints(db, 1_001_999);
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int first = service.Book(actor, 1, 19, Today, Today.AddDays(1));
        int second = service.Book(actor, 1, 44, Today, Today.AddDays(1));
        service.CheckIn(actor, first);

        Assert.Throws<BusinessRuleException>(() => service.CheckIn(actor, second));

        using UnitOfWork read = db.CreateUnitOfWork();
        var bookings = new BookingRepository(read);
        Assert.Equal(BookingStatus.CheckedIn, bookings.FindById(first)!.Status);
        Assert.Equal(BookingStatus.Reserved, bookings.FindById(second)!.Status);
        service.Cancel(actor, second);
        Assert.Equal(BookingStatus.Cancelled, bookings.FindById(second)!.Status);
    }

    [Fact]
    public void CheckIn_LifetimeIncreasedAfterBooking_RejectsBeforeOccupyingRoom()
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int id = service.Book(actor, 1, 19, Today, Today.AddDays(1));
        SetRemainingPoints(db, 999);

        Assert.Throws<BusinessRuleException>(() => service.CheckIn(actor, id));

        using UnitOfWork read = db.CreateUnitOfWork();
        Assert.Equal(BookingStatus.Reserved, new BookingRepository(read).FindById(id)!.Status);
    }

    [Fact]
    public void CheckOut_FirstStayUpgradesGuest_UsesNewTierForSecondStay()
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int first = service.Book(actor, 7, 19, Today, Today.AddDays(2));
        int second = service.Book(actor, 7, 44, Today, Today.AddDays(1));
        service.CheckIn(actor, first);
        service.CheckIn(actor, second);

        Assert.Equal(new CheckOutResult(1000, "Silver", true), service.CheckOut(actor, first));
        Assert.Equal(new CheckOutResult(600, "Silver", false), service.CheckOut(actor, second));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CheckOut_TwoStaysExactlyAtLimit_AllowsEitherOrder(bool reverse)
    {
        using var db = new TestDatabase();
        SetRemainingPoints(db, 1_002_000);
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int first = service.Book(actor, 1, 19, Today, Today.AddDays(1));
        int second = service.Book(actor, 1, 44, Today, Today.AddDays(1));
        service.CheckIn(actor, first);
        service.CheckIn(actor, second);

        // Goodwill consumed the reserve after both admissions.
        SetRemainingPoints(db, 2000);
        service.CheckOut(actor, reverse ? second : first);
        service.CheckOut(actor, reverse ? first : second);

        using UnitOfWork read = db.CreateUnitOfWork();
        Assert.Equal(int.MaxValue, new CustomerRepository(read).FindById(1)!.LifetimePoints);
        var ledger = new PointTransactionRepository(read).GetLedger(1);
        Assert.Equal(1000, Assert.Single(ledger, row => row.BookingId == first).Points);
        Assert.Equal(1000, Assert.Single(ledger, row => row.BookingId == second).Points);
    }

    [Fact]
    public void CheckOut_InsufficientCapacityAfterCheckIn_RollsBack()
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int id = service.Book(actor, 1, 19, Today, Today.AddDays(1));
        service.CheckIn(actor, id);
        SetRemainingPoints(db, 999);
        int before = new InteractionRepository(work).GetByCustomer(1).Count;

        Assert.Throws<BusinessRuleException>(() => service.CheckOut(actor, id));

        using UnitOfWork read = db.CreateUnitOfWork();
        Assert.Equal(BookingStatus.CheckedIn, new BookingRepository(read).FindById(id)!.Status);
        Assert.DoesNotContain(new PointTransactionRepository(read).GetLedger(1), row => row.BookingId == id);
        Assert.Equal(before, new InteractionRepository(read).GetByCustomer(1).Count);
        Assert.Null(new BookingRepository(read).FindById(id)!.CheckedOutAt);
        Assert.Equal(2_147_482_648, new CustomerRepository(read).FindById(1)!.LifetimePoints);
        using var connection = new SqliteConnection(db.ConnectionString);
        connection.Open();
        using var query = connection.CreateCommand();
        query.CommandText = "SELECT 1 FROM surveys WHERE BookingId = $id;";
        query.Parameters.AddWithValue("$id", id);
        Assert.Null(query.ExecuteScalar());
    }

    [Fact]
    public void CheckIn_LegacyOversizedReservation_StillAllowsCancellation()
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        Room room = new RoomRepository(work).FindById(19)!;
        int id = new BookingRepository(work).Add(
            new Booking(0, 1, room, Today, new DateTime(9999, 12, 30), actor.Id, Today));

        Assert.Throws<BusinessRuleException>(() => service.CheckIn(actor, id));
        service.Cancel(actor, id);

        using UnitOfWork read = db.CreateUnitOfWork();
        Assert.Equal(BookingStatus.Cancelled, new BookingRepository(read).FindById(id)!.Status);
    }

    [Fact]
    public void Book_VipBeyondReserve_RejectsEvenIfInt32WouldFit()
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);

        Assert.Throws<BusinessRuleException>(() =>
            service.Book(actor, 1, 19, Today, Today.AddDays(2_146_469)));
    }

    [Fact]
    public void CheckOut_LastSafeVipNight_PreservesReserve()
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int id = service.Book(actor, 1, 19, Today, Today.AddDays(2_146_468));
        service.CheckIn(actor, id);
        service.CheckOut(actor, id);

        using UnitOfWork read = db.CreateUnitOfWork();
        Assert.Equal(2_146_483_520, new CustomerRepository(read).FindById(1)!.LifetimePoints);
    }

    [Fact]
    public void CheckIn_StandardGuestMayUpgrade_ReservesVipRateForBothRooms()
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int first = service.Book(actor, 7, 19, Today, Today.AddDays(1_200_000));
        int second = service.Book(actor, 7, 44, Today, Today.AddDays(1_200_000));
        service.CheckIn(actor, first);

        Assert.Throws<BusinessRuleException>(() => service.CheckIn(actor, second));
        using UnitOfWork read = db.CreateUnitOfWork();
        Assert.Equal(BookingStatus.Reserved, new BookingRepository(read).FindById(second)!.Status);
    }

    [Fact]
    public void TierReport_TwoLargeAccounts_PreservesBothTotals()
    {
        using var db = new TestDatabase();
        using (var connection = new SqliteConnection(db.ConnectionString))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE customers SET Tier = 'VIP' WHERE Id IN (1, 2);
                UPDATE point_transactions SET Points = 1200000000, CreatedAt = '2026-12-22 09:00:00'
                    WHERE Id IN (1, 12);
                UPDATE reward_redemptions SET PointsSpent = 1100000000, RedeemedAt = '2026-12-22 10:00:00'
                    WHERE Id IN (1, 2);
                """;
            command.ExecuteNonQuery();
        }

        using UnitOfWork read = db.CreateUnitOfWork();
        var rows = new CustomerReportQuery(read).GetTierReport(Today, Today);
        var vip = Assert.Single(rows, row => row.TierName == "VIP");
        Assert.Equal(2_400_000_000L, vip.PointsEarned);
        Assert.Equal(2_200_000_000L, vip.PointsRedeemed);

        var table = new ReportTable("R3", "VIP", Today,
            [new ReportColumn("Earned", ReportColumnKind.Number), new ReportColumn("Redeemed", ReportColumnKind.Number)],
            [[vip.PointsEarned, vip.PointsRedeemed]], null);
        using var output = new MemoryStream();
        new ExcelReportExporter().Export([table], output);
        output.Position = 0;
        using var workbook = new XLWorkbook(output);
        var sheet = Assert.Single(workbook.Worksheets);
        Assert.Equal(2_400_000_000d, sheet.Cell("A6").GetDouble());
        Assert.Equal(2_200_000_000d, sheet.Cell("B6").GetDouble());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LegacyCheckedInStay_RecoveryOnDisposableDatabase_ReleasesRoom(bool guestStayed)
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        Room room = new RoomRepository(work).FindById(19)!;
        var legacy = new Booking(0, 1, room, Today, new DateTime(9999, 12, 30), actor.Id, Today);
        int id = new BookingRepository(work).Add(legacy);

        void RepairFixture(string fields)
        {
            using var connection = new SqliteConnection(db.ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = $"UPDATE bookings SET {fields} WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);
            Assert.Equal(1, command.ExecuteNonQuery());
        }

        RepairFixture("Status = 'CheckedIn', CheckedInAt = '2026-12-22 00:00:00'");
        Assert.Throws<BusinessRuleException>(() => service.CheckOut(actor, id));
        if (guestStayed)
        {
            RepairFixture("CheckOutDate = '2026-12-23'");
            service.CheckOut(actor, id);
        }
        else
        {
            RepairFixture("Status = 'Reserved', CheckedInAt = NULL");
            service.Cancel(actor, id);
        }

        using UnitOfWork read = db.CreateUnitOfWork();
        Assert.Equal(guestStayed ? BookingStatus.CheckedOut : BookingStatus.Cancelled,
            new BookingRepository(read).FindById(id)!.Status);
        Assert.Equal(guestStayed ? 16_520 : 15_520, new CustomerRepository(read).FindById(1)!.LifetimePoints);
    }

    [Fact]
    public void Book_SecondLongStayAfterCheckout_RejectsCumulativeOverflow()
    {
        using var db = new TestDatabase();
        using UnitOfWork work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        DateTime next = Today.AddDays(1_200_000);
        int first = service.Book(actor, 1, 19, Today, next);
        service.CheckIn(actor, first);
        service.CheckOut(actor, first);

        Assert.Throws<BusinessRuleException>(() =>
            service.Book(actor, 1, 19, next, next.AddDays(1_200_000)));
        using UnitOfWork read = db.CreateUnitOfWork();
        Assert.Equal(1_200_015_520, new CustomerRepository(read).FindById(1)!.LifetimePoints);
    }

    // Adjust a historical Stay line only in the disposable fixture. Redemptions do not reduce lifetime points.
    private static void SetRemainingPoints(TestDatabase db, int remaining)
    {
        using var connection = new SqliteConnection(db.ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE point_transactions SET Points = $target - (
                SELECT SUM(Points) FROM point_transactions
                WHERE CustomerId = 1 AND Reason IN ('Stay', 'Goodwill') AND Id <> 1
            ) WHERE Id = 1 AND CustomerId = 1 AND Reason = 'Stay';
            """;
        command.Parameters.AddWithValue("$target", int.MaxValue - remaining);
        Assert.Equal(1, command.ExecuteNonQuery());
    }

    private static (StayService, Employee) CreateService(UnitOfWork work)
    {
        var service = new StayService(
            new RoomRepository(work), new BookingRepository(work), new CustomerRepository(work),
            new PointTransactionRepository(work), new InteractionRepository(work),
            new SurveyScheduler(new SurveyRepository(work)), work, new FixedClock(Today));
        return (service, new EmployeeRepository(work).FindById(3)!);
    }
}
