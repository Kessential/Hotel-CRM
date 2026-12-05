using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC08, F6.2: bookings, check-in and check-out (frm203). Every method that writes checks the permission on its
/// first line (Q6), then looks up and writes inside one transaction. The transaction takes the write lock when it
/// starts, so two requests cannot both find a room free and both book it.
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

    /// <summary>frm203, booking grid: one page of the bookings that match <paramref name="filter"/>.</summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public PagedResult<BookingRow> Search(BookingFilter filter, PageRequest page)
    {
        return _bookings.SearchPage(filter, page);
    }

    /// <summary>
    /// UC08 step A2, the rooms to offer for a new booking:
    /// 1. refuses dates that are not at least one night (Q8);
    /// 2. reads the bookings around these dates and every room, one query each;
    /// 3. keeps the rooms that say they are free (Q8), ordered by number.
    /// </summary>
    /// <returns>The free rooms, each with its type and current price; empty when none is free.</returns>
    /// <exception cref="ValidationException">The check-out date is not after the check-in date.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<Room> FindAvailableRooms(DateTime checkInDate, DateTime checkOutDate)
    {
        Booking.EnsureValidDates(checkInDate, checkOutDate);
        IReadOnlyList<Booking> bookings = _bookings.FindForDates(checkInDate, checkOutDate, roomId: null);

        return _rooms.GetRoomTypes()
            .SelectMany(type => type.Rooms)
            .Where(room => room.IsAvailable(checkInDate, checkOutDate, bookings))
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
    /// 5. saves it.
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
            FindCustomer(customerId);
            Room room = _rooms.FindById(roomId)
                ?? throw new BusinessRuleException($"Không tìm thấy phòng {roomId}.");
            room.EnsureAvailable(checkInDate, checkOutDate, _bookings.FindForDates(checkInDate, checkOutDate, roomId));

            // Id 0: the database gives the real one.
            var booking = new Booking(0, customerId, room, checkInDate, checkOutDate, actor.Id, _clock.Now);
            return _bookings.Add(booking);
        });
    }

    /// <summary>
    /// F6.2.3, check-in:
    /// 1. <c>actor.EnsureCanManageStays()</c>;
    /// 2. finds the booking;
    /// 3. lets it check in, which checks the status and today's date (Q8);
    /// 4. saves it.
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
            booking.CheckIn(_clock.Now);
            _bookings.Update(booking);
        });
    }

    /// <summary>
    /// F6.2.4, check-out (flow L3, one transaction):
    /// 1. <c>actor.EnsureCanManageStays()</c>;
    /// 2. finds the booking, lets it check out (Q8) and saves it;
    /// 3. loads the customer, before any new ledger line, so the lifetime points do not count this stay yet;
    /// 4. computes the points with the tier the customer has now (Q9);
    /// 5. when there are points: writes the ledger line, lets the customer earn them and move up, saves the customer;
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
            _bookings.Update(booking);

            Customer customer = FindCustomer(booking.CustomerId);
            int points = customer.Tier.PointsFor(booking.TotalAmount);
            bool upgraded = false;
            // A ledger line is never 0, and a stay too small to earn a point is not an error (Q9).
            if (points > 0)
            {
                _points.Add(PointTransaction.ForStay(0, customer.Id, points, booking.Id, now));
                upgraded = customer.EarnPoints(points);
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
