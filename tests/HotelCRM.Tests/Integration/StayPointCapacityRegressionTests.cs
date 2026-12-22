using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>C-09: committed state at the admission limit, legacy stays and R3 totals.</summary>
public class StayPointCapacityRegressionTests
{
    private static readonly DateTime Today = new(2026, 12, 22);
    private static readonly DateTime LegacyEnd = new(9999, 12, 30);

    [Fact]
    public void CheckIn_OversizedLegacyReservation_LeavesRoomReusableAfterCancellation()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int id = AddLegacyReservation(work, actor);

        Assert.Throws<BusinessRuleException>(() => service.CheckIn(actor, id));
        AssertReserved(db, id);
        service.Cancel(actor, id);

        using var read = db.CreateUnitOfWork();
        Assert.Equal(BookingStatus.Cancelled, new BookingRepository(read).FindById(id)!.Status);
        int replacement = service.Book(actor, 3, 19, Today, Today.AddDays(1));
        AssertReserved(db, replacement);
    }

    [Fact]
    public void CheckOut_LastAdmissibleSuiteNight_CommitsFullAwardEvenOnEarlyDeparture()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int id = service.Book(actor, 1, 19, Today, Today.AddDays(2_146_468));
        service.CheckIn(actor, id);

        var result = service.CheckOut(actor, id);

        Assert.Equal(new CheckOutResult(2_146_468_000, "VIP", false), result);
        using var read = db.CreateUnitOfWork();
        AssertCheckedOut(read, 1, id, 2_146_468_000);
        Assert.Equal(2_146_483_520, new CustomerRepository(read).FindById(1)!.LifetimePoints);
    }

    [Fact]
    public void Book_OneNightBeyondReserve_LeavesBookingsAndLedgerUnchanged()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        var bookings = new BookingRepository(work).GetByCustomer(1);
        var ledger = new PointTransactionRepository(work).GetLedger(1);

        Assert.Throws<BusinessRuleException>(() =>
            service.Book(actor, 1, 19, Today, Today.AddDays(2_146_469)));

        using var read = db.CreateUnitOfWork();
        Assert.Equal(bookings, new BookingRepository(read).GetByCustomer(1));
        Assert.Equal(ledger, new PointTransactionRepository(read).GetLedger(1));
        Assert.Equal(15_520, new CustomerRepository(read).FindById(1)!.LifetimePoints);
    }

    [Fact]
    public void CheckIn_CombinedAwardsExceedLimit_FirstCanStillCheckOut()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int first = service.Book(actor, 1, 19, Today, Today.AddDays(1_200_000));
        int second = service.Book(actor, 1, 17, Today, Today.AddDays(2_400_000));
        service.CheckIn(actor, first);

        Assert.Throws<BusinessRuleException>(() => service.CheckIn(actor, second));
        AssertReserved(db, second);
        service.CheckOut(actor, first);

        using var read = db.CreateUnitOfWork();
        AssertCheckedOut(read, 1, first, 1_200_000_000);
        Assert.Equal(1_200_015_520, new CustomerRepository(read).FindById(1)!.LifetimePoints);
    }

    [Fact]
    public void Book_GoldStayExceedingLimitOnlyAtVipRate_RefusedBeforeInsert()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        var before = new BookingRepository(work).GetByCustomer(11);

        // Gold would earn 1,650,000,000, but an upgrade before departure would yield 2,200,000,000.
        Assert.Throws<BusinessRuleException>(() =>
            service.Book(actor, 11, 19, Today, Today.AddDays(2_200_000)));

        using var read = db.CreateUnitOfWork();
        Assert.Equal(before, new BookingRepository(read).GetByCustomer(11));
        var customer = new CustomerRepository(read).FindById(11)!;
        Assert.Equal("Gold", customer.Tier.Name);
        Assert.Equal(5_520, customer.LifetimePoints);
    }

    [Fact]
    public void CheckOut_GoldGuestPromotedDuringLongStay_EarnsVipPointsOnDeparture()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int suite = service.Book(actor, 11, 19, Today, Today.AddDays(1_000_000));
        int deluxe = service.Book(actor, 11, 9, Today, Today.AddDays(51));
        service.CheckIn(actor, suite);
        service.CheckIn(actor, deluxe);

        var promotion = service.CheckOut(actor, deluxe);
        var departure = service.CheckOut(actor, suite);

        Assert.Equal(new CheckOutResult(9_562, "VIP", true), promotion);
        Assert.Equal(new CheckOutResult(1_000_000_000, "VIP", false), departure);
        using var read = db.CreateUnitOfWork();
        AssertCheckedOut(read, 11, deluxe, 9_562);
        AssertCheckedOut(read, 11, suite, 1_000_000_000);
        var customer = new CustomerRepository(read).FindById(11)!;
        Assert.Equal("VIP", customer.Tier.Name);
        Assert.Equal(1_000_015_082, customer.LifetimePoints);
    }

    [Fact]
    public void CheckOut_OversizedLegacyStay_RollsBackWithoutRepairingTheFixture()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int id = AddLegacyReservation(work, actor);
        var bookings = new BookingRepository(work);
        var legacy = bookings.FindById(id)!;
        legacy.CheckIn(Today);
        bookings.Update(legacy);
        var ledger = new PointTransactionRepository(work).GetLedger(1);
        var interactions = new InteractionRepository(work).GetByCustomer(1).Select(i => i.Id).ToArray();

        Assert.Throws<BusinessRuleException>(() => service.CheckOut(actor, id));

        using var read = db.CreateUnitOfWork();
        var stay = new BookingRepository(read).FindById(id)!;
        Assert.Equal(BookingStatus.CheckedIn, stay.Status);
        Assert.Equal(Today, stay.CheckedInAt);
        Assert.Null(stay.CheckedOutAt);
        Assert.Equal(LegacyEnd, stay.CheckOutDate);
        Assert.Equal(ledger, new PointTransactionRepository(read).GetLedger(1));
        Assert.Equal(interactions, new InteractionRepository(read).GetByCustomer(1).Select(i => i.Id));
        Assert.False(new SurveyRepository(read).ExistsForBooking(id));
        var customer = new CustomerRepository(read).FindById(1)!;
        Assert.Equal(15_520, customer.LifetimePoints);
        Assert.Equal("VIP", customer.Tier.Name);
    }

    [Fact]
    public void GetTierReport_TwoLargeVipStays_IncludesOriginalSeedEarnings()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        foreach (var (customer, room) in new[] { (1, 19), (3, 44) })
        {
            int id = service.Book(actor, customer, room, Today, Today.AddDays(1_200_000));
            service.CheckIn(actor, id);
            service.CheckOut(actor, id);
        }

        using var read = db.CreateUnitOfWork();
        var rows = new CustomerReportQuery(read).GetTierReport(null, null);

        Assert.Equal(2_400_046_280L, Assert.Single(rows, r => r.TierName == "VIP").PointsEarned);
        Assert.Equal(2_400_086_355L, rows.Sum(r => r.PointsEarned));
    }

    [Fact]
    public void GetTierReport_EachTierFitsInt32_CombinedEarningsRemainInt64()
    {
        using var db = new TestDatabase();
        // Isolate R3 aggregation across stored tiers. A real checkout would promote Gold to VIP.
        using (var connection = new SqliteConnection(db.ConnectionString))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE point_transactions SET Points = Points + 1200000000
                WHERE Id IN (1, 25) AND Reason = 'Stay';
                """;
            Assert.Equal(2, command.ExecuteNonQuery());
        }

        using var read = db.CreateUnitOfWork();
        var rows = new CustomerReportQuery(read).GetTierReport(null, null);

        Assert.Equal(1_200_046_280L, Assert.Single(rows, r => r.TierName == "VIP").PointsEarned);
        Assert.Equal(1_200_026_180L, Assert.Single(rows, r => r.TierName == "Gold").PointsEarned);
        Assert.All(rows, row => Assert.InRange(row.PointsEarned, 0L, (long)int.MaxValue));
        Assert.Equal(2_400_086_355L, rows.Sum(row => row.PointsEarned));
    }

    [Fact]
    public void CheckIn_PastReservation_RefusedButCancellable()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int id = service.Book(actor, 1, 44, Today.AddDays(-3), Today.AddDays(-1));

        Assert.Throws<BusinessRuleException>(() => service.CheckIn(actor, id));
        AssertReserved(db, id);
        service.Cancel(actor, id);

        using var read = db.CreateUnitOfWork();
        Assert.Equal(BookingStatus.Cancelled, new BookingRepository(read).FindById(id)!.Status);
    }

    [Fact]
    public void CheckIn_OverdueStay_StillConsumesPointCapacity()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int first = service.Book(actor, 1, 19, Today, Today.AddDays(1));
        int second = service.Book(actor, 1, 44, Today.AddDays(2), Today.AddDays(2_146_470));
        service.CheckIn(actor, first);
        var (later, receptionist) = CreateService(work, Today.AddDays(2));

        Assert.Throws<BusinessRuleException>(() => later.CheckIn(receptionist, second));
        AssertReserved(db, second);

        using var read = db.CreateUnitOfWork();
        var overdue = new BookingRepository(read).FindById(first)!;
        Assert.True(overdue.IsOverdue(Today.AddDays(2)));
        Assert.Equal(BookingStatus.CheckedIn, overdue.Status);
    }

    [Fact]
    public async Task CheckIn_CompetingConnections_AdmitsExactlyOneStay()
    {
        using var db = new TestDatabase();
        using var work = db.CreateUnitOfWork();
        var (service, actor) = CreateService(work);
        int first = service.Book(actor, 1, 19, Today, Today.AddDays(1_200_000));
        int second = service.Book(actor, 1, 44, Today, Today.AddDays(1_200_000));
        using var start = new Barrier(2);

        bool TryCheckIn(int id)
        {
            using var request = db.CreateUnitOfWork();
            var (stays, receptionist) = CreateService(request);
            Assert.True(start.SignalAndWait(TimeSpan.FromSeconds(10)));
            try
            {
                stays.CheckIn(receptionist, id);
                return true;
            }
            catch (BusinessRuleException)
            {
                return false;
            }
        }

        bool[] results = await Task.WhenAll(Task.Run(() => TryCheckIn(first)), Task.Run(() => TryCheckIn(second)));

        Assert.NotEqual(results[0], results[1]);
        int admitted = results[0] ? first : second;
        int refused = results[0] ? second : first;
        AssertReserved(db, refused);
        using var read = db.CreateUnitOfWork();
        Assert.Equal(BookingStatus.CheckedIn, new BookingRepository(read).FindById(admitted)!.Status);
        service.CheckOut(actor, admitted);
        AssertCheckedOut(read, 1, admitted, 1_200_000_000);
    }

    private static int AddLegacyReservation(UnitOfWork work, Employee actor)
    {
        var room = new RoomRepository(work).FindById(19)!;
        return new BookingRepository(work).Add(new Booking(0, 1, room, Today, LegacyEnd, actor.Id, Today));
    }

    private static void AssertReserved(TestDatabase db, int id)
    {
        using var read = db.CreateUnitOfWork();
        var booking = new BookingRepository(read).FindById(id)!;
        Assert.Equal(BookingStatus.Reserved, booking.Status);
        Assert.Null(booking.CheckedInAt);
        Assert.Null(booking.CheckedOutAt);
    }

    private static void AssertCheckedOut(UnitOfWork read, int customerId, int id, int points)
    {
        var booking = new BookingRepository(read).FindById(id)!;
        Assert.Equal(BookingStatus.CheckedOut, booking.Status);
        Assert.Equal(Today, booking.CheckedOutAt);
        var ledger = new PointTransactionRepository(read).GetLedger(customerId);
        Assert.Equal(points, Assert.Single(ledger, row => row.BookingId == id).Points);
        Assert.True(new SurveyRepository(read).ExistsForBooking(id));
    }

    private static (StayService, Employee) CreateService(UnitOfWork work, DateTime? date = null)
    {
        var service = new StayService(
            new RoomRepository(work), new BookingRepository(work), new CustomerRepository(work),
            new PointTransactionRepository(work), new InteractionRepository(work),
            new SurveyScheduler(new SurveyRepository(work)), work, new FixedClock(date ?? Today));
        return (service, new EmployeeRepository(work).FindById(3)!);
    }
}
