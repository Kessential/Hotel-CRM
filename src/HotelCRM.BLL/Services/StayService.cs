using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC08: the room catalogue (F6.1, frm202) and bookings, check-in and check-out (F6.2, frm203). Every method that
/// writes checks the permission on its first line (Q6), then looks up and writes inside one transaction. The
/// transaction takes the write lock when it starts, so two requests cannot both find a room free and both book it.
/// </summary>
public sealed class StayService
{
    private readonly IRoomRepository _rooms;
    private readonly IBookingRepository _bookings;
    private readonly ICustomerRepository _customers;
    private readonly IPointTransactionRepository _points;
    private readonly IInteractionRepository _interactions;
    private readonly ISurveyScheduler _surveys;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Creates the service on the request's repositories and unit of work.</summary>
    /// <param name="surveys">Creates the survey of a finished stay in the survey subsystem (L3).</param>
    public StayService(
        IRoomRepository rooms,
        IBookingRepository bookings,
        ICustomerRepository customers,
        IPointTransactionRepository points,
        IInteractionRepository interactions,
        ISurveyScheduler surveys,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _rooms = rooms;
        _bookings = bookings;
        _customers = customers;
        _points = points;
        _interactions = interactions;
        _surveys = surveys;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>
    /// frm001, the stay figures; every role may read:
    /// 1. reads the bookings that are checked in;
    /// 2. reads the reserved bookings touching today and keeps those that start today;
    /// 3. keeps, among the checked-in bookings, those the booking marks as leaving today or overdue.
    /// </summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public StayHomeStats GetHomeStats()
    {
        DateTime today = _clock.Now.Date;
        // One page of the largest size: a hotel has far fewer rooms than that.
        var byRoom = new PageRequest(1, 100, nameof(BookingRow.RoomNumber));
        PagedResult<BookingRow> inHouse = _bookings.SearchPage(new BookingFilter(Status: BookingStatus.CheckedIn), byRoom);
        List<BookingRow> arriving = _bookings
            .SearchPage(new BookingFilter(From: today, To: today, Status: BookingStatus.Reserved), byRoom)
            .Items
            .Where(booking => booking.CheckInDate.Date == today)
            .ToList();

        List<BookingRow> dueOut = inHouse.Items
            .Where(booking => booking.IsDueOut(today))
            .OrderBy(booking => booking.CheckOutDate)
            .ThenBy(booking => booking.RoomNumber)
            .ToList();

        return new StayHomeStats(inHouse.TotalCount, inHouse.Items, arriving, dueOut);
    }

    /// <summary>frm202: every room type with its rooms; every role may read.</summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<RoomType> GetRoomTypes()
    {
        return _rooms.GetRoomTypes();
    }

    /// <summary>
    /// frm202, the room map: every room by floor with its state today (free, occupied, reserved); every role may
    /// read. "Today" comes from the clock.
    /// </summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<RoomMapRow> GetRoomMap()
    {
        return _rooms.GetRoomMap(_clock.Now.Date);
    }

    /// <summary>
    /// F6.1, adds a room type, or edits one when <paramref name="id"/> is given:
    /// 1. <c>actor.EnsureCanManageCatalogs()</c>;
    /// 2. when editing, finds the room type;
    /// 3. builds it, which checks the fields;
    /// 4. looks up whether another type uses the name, ignoring letter case, and lets the room type refuse it;
    /// 5. saves it. A new price applies to later bookings only, since a booking keeps its own (Q8).
    /// </summary>
    /// <returns>The Id of the saved room type.</returns>
    /// <exception cref="AuthorizationException">The actor may not edit the catalogues.</exception>
    /// <exception cref="ValidationException">The name is empty, or the price or capacity is not positive.</exception>
    /// <exception cref="BusinessRuleException">No room type has this Id, or the name is taken.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public int SaveRoomType(Employee actor, int? id, string name, decimal pricePerNight, int capacity)
    {
        actor.EnsureCanManageCatalogs();

        return _unitOfWork.Execute(() =>
        {
            if (id is { } existingId)
            {
                FindRoomType(existingId);
            }

            // Id 0 for a new type: no stored one has it, so the name lookup leaves nothing out.
            var roomType = new RoomType(id ?? 0, name, pricePerNight, capacity);
            roomType.EnsureNameUnique(_rooms.GetRoomTypes().Any(other =>
                other.Id != roomType.Id && string.Equals(other.Name, roomType.Name, StringComparison.OrdinalIgnoreCase)));

            if (id is null)
            {
                return _rooms.AddRoomType(roomType);
            }

            _rooms.UpdateRoomType(roomType);
            return roomType.Id;
        });
    }

    /// <summary>
    /// F6.1, adds a room, or edits one when <paramref name="id"/> is given:
    /// 1. <c>actor.EnsureCanManageCatalogs()</c>;
    /// 2. when editing, finds the room; finds its room type;
    /// 3. builds the room, which checks the fields;
    /// 4. looks up whether another room of the hotel uses the number, ignoring letter case, and lets the room
    ///    refuse it;
    /// 5. saves it.
    /// </summary>
    /// <returns>The Id of the saved room.</returns>
    /// <exception cref="AuthorizationException">The actor may not edit the catalogues.</exception>
    /// <exception cref="ValidationException">The number is empty or the floor is not positive.</exception>
    /// <exception cref="BusinessRuleException">No room or room type has this Id, or the number is taken.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public int SaveRoom(Employee actor, int? id, int roomTypeId, string number, int floor)
    {
        actor.EnsureCanManageCatalogs();

        return _unitOfWork.Execute(() =>
        {
            if (id is { } existingId)
            {
                FindRoom(existingId);
            }

            var room = new Room(id ?? 0, number, floor, FindRoomType(roomTypeId));
            room.EnsureNumberUnique(_rooms.GetRoomTypes().SelectMany(type => type.Rooms).Any(other =>
                other.Id != room.Id && string.Equals(other.Number, room.Number, StringComparison.OrdinalIgnoreCase)));

            if (id is null)
            {
                return _rooms.AddRoom(room);
            }

            _rooms.UpdateRoom(room);
            return room.Id;
        });
    }

    /// <summary>frm203, stay detail: the booking with this Id as a grid row, or null when there is none.</summary>
    /// <exception cref="AuthorizationException">The employee may not work with stays.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public BookingRow? FindStay(Employee actor, int bookingId)
    {
        actor.EnsureCanManageStays();
        return _bookings.FindRow(bookingId);
    }

    /// <summary>frm203, booking grid: one page of the bookings that match <paramref name="filter"/>.</summary>
    /// <exception cref="AuthorizationException">The employee may not work with stays.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public PagedResult<BookingRow> Search(Employee actor, BookingFilter filter, PageRequest page)
    {
        actor.EnsureCanManageStays();
        return _bookings.SearchPage(filter, page);
    }

    /// <summary>
    /// frm203, "Đặt phòng": one page of the customers whose name, phone, email or identity number contains
    /// <paramref name="keyword"/> (every customer when it is blank).
    /// </summary>
    /// <exception cref="AuthorizationException">The employee may not work with stays.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public PagedResult<CustomerRow> SearchCustomers(Employee actor, string? keyword, PageRequest page)
    {
        actor.EnsureCanManageStays();
        return _customers.SearchPage(new CustomerFilter(keyword), page);
    }

    /// <summary>
    /// UC08 step A2, the rooms to offer for a new booking:
    /// 1. <c>actor.EnsureCanManageStays()</c>;
    /// 2. refuses dates that are not at least one night (Q8);
    /// 3. reads the bookings around these dates and every room, one query each;
    /// 4. keeps the rooms that say they are free (Q8; today from the clock, for guests past the check-out day),
    ///    ordered by number.
    /// </summary>
    /// <returns>The free rooms, each with its type and current price; empty when none is free.</returns>
    /// <exception cref="AuthorizationException">The employee may not work with stays.</exception>
    /// <exception cref="ValidationException">The check-out date is not after the check-in date.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<Room> FindAvailableRooms(Employee actor, DateTime checkInDate, DateTime checkOutDate)
    {
        actor.EnsureCanManageStays();
        Booking.EnsureValidDates(checkInDate, checkOutDate);
        IReadOnlyList<Booking> bookings = _bookings.FindForDates(checkInDate, checkOutDate, roomId: null);
        DateTime today = _clock.Now.Date;

        return _rooms.GetRoomTypes()
            .SelectMany(type => type.Rooms)
            .Where(room => room.IsAvailable(checkInDate, checkOutDate, bookings, today))
            .OrderBy(room => room.Number, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// F6.2.2, new booking (BM5):
    /// 1. <c>actor.EnsureCanManageStays()</c>;
    /// 2. finds the customer and the room;
    /// 3. lets the room refuse dates another booking holds (Q8), checked again here because the room may have been
    ///    taken since the search;
    /// 4. builds the booking, which checks the dates and fixes the price per night (Q8);
    /// 5. checks point capacity and saves it.
    /// </summary>
    /// <returns>The Id of the new booking.</returns>
    /// <exception cref="AuthorizationException">The actor may not manage stays.</exception>
    /// <exception cref="ValidationException">The check-out date is not after the check-in date.</exception>
    /// <exception cref="BusinessRuleException">The customer or room does not exist, or the room is taken.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public int Book(Employee actor, int customerId, int roomId, DateTime checkInDate, DateTime checkOutDate)
    {
        actor.EnsureCanManageStays();

        return _unitOfWork.Execute(() =>
        {
            Customer customer = FindCustomer(customerId);
            Room room = FindRoom(roomId);
            room.EnsureAvailable(
                checkInDate, checkOutDate, _bookings.FindForDates(checkInDate, checkOutDate, roomId), _clock.Now.Date);

            // Id 0: the database gives the real one.
            var booking = new Booking(0, customerId, room, checkInDate, checkOutDate, actor.Id, _clock.Now);
            EnsurePointCapacity(customer, booking);
            return _bookings.Add(booking);
        });
    }

    /// <summary>
    /// F6.2.3, check-in:
    /// 1. <c>actor.EnsureCanManageStays()</c>;
    /// 2. finds the booking;
    /// 3. lets it check in, which checks the status and today's date (Q8);
    /// 4. lets the room check that no other guest is still in it (Q8);
    /// 5. rechecks point capacity and saves it.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not manage stays.</exception>
    /// <exception cref="BusinessRuleException">No booking has this Id, or it cannot be checked in (Q8).</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void CheckIn(Employee actor, int bookingId)
    {
        actor.EnsureCanManageStays();

        _unitOfWork.Execute(() =>
        {
            Booking booking = FindBooking(bookingId);
            DateTime today = _clock.Now.Date;
            booking.CheckIn(_clock.Now);
            FindRoom(booking.RoomId).EnsureVacant(_bookings.FindForDates(today, today, booking.RoomId));
            EnsurePointCapacity(FindCustomer(booking.CustomerId), booking);
            _bookings.Update(booking);
        });
    }

    private const int GoodwillReserve = 1_000_000;

    // Other reservations do not consume capacity. Recheck under the write lock at admission.
    // A guest may upgrade before checkout. Round each stay separately at the highest rate.
    private void EnsurePointCapacity(Customer customer, Booking candidate)
    {
        var highestTier = new VipTier();
        int remaining = int.MaxValue - customer.LifetimePoints - GoodwillReserve;
        int required = highestTier.PointsFor(candidate.TotalAmount);
        foreach (BookingRow stay in _bookings.GetByCustomer(customer.Id))
        {
            if (stay.Status != BookingStatus.CheckedIn || stay.Id == candidate.Id)
            {
                continue;
            }

            int points = highestTier.PointsFor(stay.Amount);
            if (points > remaining)
            {
                throw new BusinessRuleException("Điểm các lượt đang ở vượt giới hạn tích lũy của khách.");
            }

            remaining -= points;
        }

        if (required > remaining)
        {
            throw new BusinessRuleException("Khách không còn đủ hạn mức tích điểm cho lượt lưu trú này.");
        }
    }

    /// <summary>
    /// F6.2.4, check-out (flow L3, one transaction):
    /// 1. <c>actor.EnsureCanManageStays()</c>;
    /// 2. finds the booking and lets it check out (Q8);
    /// 3. loads the customer, before any new ledger line, so the lifetime points do not count this stay yet;
    /// 4. computes the points with the current tier, applies any award and promotion (Q9);
    /// 5. saves the booking and, for a positive award, the ledger line and customer;
    /// 6. records the check-out as a System interaction;
    /// 7. asks the survey subsystem for the survey of this stay.
    /// An exception at any step, the survey included, leaves nothing written.
    /// </summary>
    /// <returns>The points earned and the customer's tier afterwards.</returns>
    /// <exception cref="AuthorizationException">The actor may not manage stays.</exception>
    /// <exception cref="BusinessRuleException">
    /// No booking has this Id, it is not checked in (Q8), or it already has a survey.
    /// </exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public CheckOutResult CheckOut(Employee actor, int bookingId)
    {
        actor.EnsureCanManageStays();

        return _unitOfWork.Execute(() =>
        {
            DateTime now = _clock.Now;
            Booking booking = FindBooking(bookingId);
            booking.CheckOut(now);

            Customer customer = FindCustomer(booking.CustomerId);
            int points = customer.Tier.PointsFor(booking.TotalAmount);
            bool upgraded = points > 0 && customer.EarnPoints(points);
            _bookings.Update(booking);

            // A ledger line is never 0, and a stay too small to earn a point is not an error (Q9).
            if (points > 0)
            {
                _points.Add(PointTransaction.ForStay(0, customer.Id, points, booking.Id, now));
                _customers.Update(customer);
            }

            _interactions.Add(new Interaction(
                0, customer.Id, ContactChannel.System, $"Trả phòng, cộng {points} điểm", now,
                employeeId: null, ticketId: null));
            _surveys.ScheduleFor(booking.Id, now);

            return new CheckOutResult(points, customer.Tier.Name, upgraded);
        });
    }

    /// <summary>
    /// F6.2.2, cancel a booking:
    /// 1. <c>actor.EnsureCanManageStays()</c>;
    /// 2. finds the booking;
    /// 3. lets it cancel, which only a Reserved booking can (Q8);
    /// 4. saves it. The booking is kept; it no longer blocks its room.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not manage stays.</exception>
    /// <exception cref="BusinessRuleException">No booking has this Id, or it is not Reserved.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void Cancel(Employee actor, int bookingId)
    {
        actor.EnsureCanManageStays();

        _unitOfWork.Execute(() =>
        {
            Booking booking = FindBooking(bookingId);
            booking.Cancel();
            _bookings.Update(booking);
        });
    }

    private RoomType FindRoomType(int roomTypeId)
    {
        return _rooms.FindRoomType(roomTypeId)
            ?? throw new BusinessRuleException($"Không tìm thấy loại phòng {roomTypeId}.");
    }

    private Room FindRoom(int roomId)
    {
        return _rooms.FindById(roomId)
            ?? throw new BusinessRuleException($"Không tìm thấy phòng {roomId}.");
    }

    private Booking FindBooking(int bookingId)
    {
        return _bookings.FindById(bookingId)
            ?? throw new BusinessRuleException($"Không tìm thấy đặt phòng {bookingId}.");
    }

    private Customer FindCustomer(int customerId)
    {
        return _customers.FindById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng {customerId}.");
    }
}
