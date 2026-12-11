using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;
using Microsoft.Data.Sqlite;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Flow L3, check-out, through <see cref="StayService"/> on a temporary database: TC2-11 (the whole flow, with the
/// real survey subsystem) and TC2-12 (a failure in the last step rolls everything back).
/// <para>
/// Data of both: a new Standard customer who earned 900 points on an earlier stay, now checked in for 2 nights of
/// 2.500.000đ (08/12-10/12). By hand (Q9): 5.000.000 / 10.000 x 1,0 = 500 points, 900 + 500 = 1.400, Silver.
/// </para>
/// </summary>
public class StayServiceIntegrationTests
{
    // Seed account "letan".
    private const int ReceptionistId = 3;

    // Seed account "an".
    private const int AgentId = 4;

    private static readonly DateTime Now = new(2026, 12, 10, 11, 0, 0);

    [Fact]
    [Trait("TC", "TC2-11")]
    public void CheckOut_CheckedInBooking_AddsPointsUpgradesAndSchedulesSurvey()
    {
        // Arrange
        using var database = new TestDatabase();
        (int customerId, int bookingId) = InsertGuestInHouse(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new SurveyScheduler(new SurveyRepository(unitOfWork)));

        // Act
        CheckOutResult result = service.CheckOut(Receptionist(unitOfWork), bookingId);

        // Assert: read back through a unit of work of its own, so only committed data is seen.
        Assert.Equal(new CheckOutResult(500, "Silver", true), result);

        using UnitOfWork reading = database.CreateUnitOfWork();
        Booking booking = new BookingRepository(reading).FindById(bookingId)!;
        Assert.Equal(BookingStatus.CheckedOut, booking.Status);
        Assert.Equal(Now, booking.CheckedOutAt);

        PointLedgerRow line = Assert.Single(
            new PointTransactionRepository(reading).GetLedger(customerId), row => row.BookingId == bookingId);
        Assert.Equal(PointReason.Stay, line.Reason);
        Assert.Equal(500, line.Points);

        Customer customer = new CustomerRepository(reading).FindById(customerId)!;
        Assert.Equal("Silver", customer.Tier.Name);
        Assert.Equal(1400, customer.LifetimePoints);

        Interaction interaction = Assert.Single(new InteractionRepository(reading).GetByCustomer(customerId));
        Assert.Equal(ContactChannel.System, interaction.Channel);
        Assert.Equal("Trả phòng, cộng 500 điểm", interaction.Summary);

        Assert.Equal(1, CountPendingSurveys(database, bookingId));
    }

    [Fact]
    [Trait("TC", "TC2-12")]
    public void CheckOut_SurveySchedulerFails_RollsBackEverything()
    {
        // Arrange
        using var database = new TestDatabase();
        (int customerId, int bookingId) = InsertGuestInHouse(database);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var surveys = new FakeSurveyScheduler();
        var failure = new BusinessRuleException("Không tạo được phiếu khảo sát.");
        surveys.FailWith(failure);
        StayService service = NewService(unitOfWork, surveys);

        // Act
        var thrown = Assert.Throws<BusinessRuleException>(
            () => service.CheckOut(Receptionist(unitOfWork), bookingId));

        // Assert
        Assert.Same(failure, thrown);

        using UnitOfWork reading = database.CreateUnitOfWork();
        Booking booking = new BookingRepository(reading).FindById(bookingId)!;
        Assert.Equal(BookingStatus.CheckedIn, booking.Status);
        Assert.Null(booking.CheckedOutAt);

        // Only the 900 points of the earlier stay.
        Assert.Equal(900, new PointTransactionRepository(reading).GetBalance(customerId));
        Assert.Equal("Standard", new CustomerRepository(reading).FindById(customerId)!.Tier.Name);
        Assert.Empty(new InteractionRepository(reading).GetByCustomer(customerId));
    }

    // A booking made ahead is valid, but the guest before has not been checked out of the room yet.
    [Fact]
    public void CheckIn_RoomStillOccupied_IsRefusedUntilTheGuestChecksOut()
    {
        using var database = new TestDatabase();
        (int customerId, int currentId) = InsertGuestInHouse(database);
        int nextId = InsertNextBooking(database, customerId, currentId);

        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new FakeSurveyScheduler());

        Assert.Throws<BusinessRuleException>(() => service.CheckIn(Receptionist(unitOfWork), nextId));
        Assert.Equal(BookingStatus.Reserved, new BookingRepository(unitOfWork).FindById(nextId)!.Status);

        service.CheckOut(Receptionist(unitOfWork), currentId);
        service.CheckIn(Receptionist(unitOfWork), nextId);
        Assert.Equal(BookingStatus.CheckedIn, new BookingRepository(unitOfWork).FindById(nextId)!.Status);
    }

    // The same room from today (10/12) for two nights, booked a week before.
    private static int InsertNextBooking(TestDatabase database, int customerId, int currentId)
    {
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var bookings = new BookingRepository(unitOfWork);
        Room room = new RoomRepository(unitOfWork).FindById(bookings.FindById(currentId)!.RoomId)!;
        return bookings.Add(new Booking(
            0, customerId, room, new DateTime(2026, 12, 10), new DateTime(2026, 12, 12), ReceptionistId,
            new DateTime(2026, 12, 3)));
    }

    // ---- The reads of frm203 hold guests' data, so the service refuses the customer care agent ----

    [Fact]
    public void Search_ByAgent_ThrowsAuthorization()
    {
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new FakeSurveyScheduler());

        Assert.Throws<AuthorizationException>(
            () => service.Search(Agent(unitOfWork), new BookingFilter(), new PageRequest(1)));
    }

    [Fact]
    public void FindStay_ByAgent_ThrowsAuthorization()
    {
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new FakeSurveyScheduler());

        Assert.Throws<AuthorizationException>(() => service.FindStay(Agent(unitOfWork), 1));
    }

    [Fact]
    public void SearchCustomers_ByAgent_ThrowsAuthorization()
    {
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new FakeSurveyScheduler());

        Assert.Throws<AuthorizationException>(
            () => service.SearchCustomers(Agent(unitOfWork), "an", new PageRequest(1)));
    }

    [Fact]
    public void FindAvailableRooms_ByAgent_ThrowsAuthorization()
    {
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new FakeSurveyScheduler());

        Assert.Throws<AuthorizationException>(
            () => service.FindAvailableRooms(Agent(unitOfWork), new DateTime(2026, 12, 20), new DateTime(2026, 12, 22)));
    }

    // The counterpart of the four refusals above: if the guard asked for a permission the receptionist
    // does not have, those tests would still pass, so this one fails instead.
    [Fact]
    public void Reads_ByReceptionist_AreAllowed()
    {
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        StayService service = NewService(unitOfWork, new FakeSurveyScheduler());
        Employee receptionist = Receptionist(unitOfWork);

        Assert.NotNull(service.Search(receptionist, new BookingFilter(), new PageRequest(1)));
        Assert.NotNull(service.SearchCustomers(receptionist, "an", new PageRequest(1)));
        Assert.NotEmpty(service.FindAvailableRooms(receptionist, new DateTime(2026, 12, 20), new DateTime(2026, 12, 22)));
        service.FindStay(receptionist, 1);
    }

    private static Employee Agent(UnitOfWork unitOfWork)
    {
        return new EmployeeRepository(unitOfWork).FindById(AgentId)!;
    }

    // A customer of this test's own, an earlier finished stay with its 900 points, and the stay to check out.
    private static (int CustomerId, int BookingId) InsertGuestInHouse(TestDatabase database)
    {
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var customers = new CustomerRepository(unitOfWork);
        var rooms = new RoomRepository(unitOfWork);
        var bookings = new BookingRepository(unitOfWork);

        int customerId = customers.Add(new Customer(
            0, "Khách Trả Phòng", "0999111222", "tra.phong@example.com", "001099111222", "Việt Nam",
            dateOfBirth: null, marketingConsent: false, notes: "", new DateTime(2026, 10, 1)));

        var type = new RoomType(0, "Loại phòng kiểm thử", 2_500_000m, 2);
        int typeId = rooms.AddRoomType(type);
        int roomId = rooms.AddRoom(new Room(0, "T01", 1, new RoomType(typeId, type.Name, type.PricePerNight, 2)));
        Room room = rooms.FindById(roomId)!;

        var earlier = new Booking(
            0, customerId, room, new DateTime(2026, 11, 1), new DateTime(2026, 11, 2), ReceptionistId,
            new DateTime(2026, 10, 20));
        earlier.CheckIn(new DateTime(2026, 11, 1, 14, 0, 0));
        earlier.CheckOut(new DateTime(2026, 11, 2, 11, 0, 0));
        int earlierId = bookings.Add(earlier);
        new PointTransactionRepository(unitOfWork).Add(
            PointTransaction.ForStay(0, customerId, 900, earlierId, new DateTime(2026, 11, 2, 11, 0, 0)));

        var current = new Booking(
            0, customerId, room, new DateTime(2026, 12, 8), new DateTime(2026, 12, 10), ReceptionistId,
            new DateTime(2026, 12, 1));
        current.CheckIn(new DateTime(2026, 12, 8, 14, 0, 0));
        return (customerId, bookings.Add(current));
    }

    private static StayService NewService(UnitOfWork unitOfWork, ISurveyScheduler surveys)
    {
        return new StayService(
            new RoomRepository(unitOfWork),
            new BookingRepository(unitOfWork),
            new CustomerRepository(unitOfWork),
            new PointTransactionRepository(unitOfWork),
            new InteractionRepository(unitOfWork),
            surveys,
            unitOfWork,
            new FixedClock(Now));
    }

    private static Employee Receptionist(UnitOfWork unitOfWork)
    {
        return new EmployeeRepository(unitOfWork).FindById(ReceptionistId)!;
    }

    // Counted in SQL: the table belongs to the other subsystem, and the test only asks whether the row is there.
    private static long CountPendingSurveys(TestDatabase database, int bookingId)
    {
        using var connection = new SqliteConnection(database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM surveys WHERE BookingId = $bookingId AND Status = 'Pending';";
        command.Parameters.AddWithValue("$bookingId", bookingId);
        return (long)command.ExecuteScalar()!;
    }
}
