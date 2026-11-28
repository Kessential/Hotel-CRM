using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Hotel.Queries;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;

namespace HotelCRM.Business.Services;

/// <summary>
/// Use case UC08 "Đặt phòng và lưu trú" (F6, frm203, BM5). The service reads what a rule needs and passes it
/// to <see cref="Booking"/>, <see cref="Room"/> and <see cref="Customer"/>, which decide and throw.
/// Still to come with the SQLite layer: one transaction for check-out (L3) and the survey through
/// <c>ISurveyScheduler</c>; the actor check once login exists.
/// </summary>
public sealed class StayService
{
    private readonly IBookingRepository _bookings;
    private readonly IRoomRepository _rooms;
    private readonly ICustomerRepository _customers;
    private readonly IPointLedgerRepository _ledger;
    private readonly IStayQuery _query;

    /// <summary>Creates the service; every dependency is an interface given by Program.cs.</summary>
    public StayService(
        IBookingRepository bookings,
        IRoomRepository rooms,
        ICustomerRepository customers,
        IPointLedgerRepository ledger,
        IStayQuery query)
    {
        _bookings = bookings;
        _rooms = rooms;
        _customers = customers;
        _ledger = ledger;
        _query = query;
    }

    /// <summary>One page of the booking list, filtered and sorted by the database.</summary>
    public PagedResult<StayListRow> Search(StaySearch search, PageRequest page)
    {
        return _query.Search(search, page);
    }

    /// <summary>Room types with their room counts (frm202 master).</summary>
    public IReadOnlyList<RoomTypeRow> GetRoomTypes()
    {
        return _query.GetRoomTypes();
    }

    /// <summary>Rooms of one type with their state today (frm202 detail, tab "Phòng").</summary>
    public IReadOnlyList<RoomRow> GetRooms(int roomTypeId, DateTime today)
    {
        return _query.GetRooms(roomTypeId, today);
    }

    /// <summary>Coming and current stays of one room type (frm202 detail, tab "Lịch đặt sắp tới").</summary>
    public IReadOnlyList<StayListRow> GetUpcomingStays(int roomTypeId, DateTime today)
    {
        return _query.GetUpcomingStays(roomTypeId, today);
    }

    /// <summary>
    /// Sets or removes the picture of a room type (frm202). Steps: 1. read the room type;
    /// 2. the room type checks the path; 3. save it.
    /// </summary>
    /// <returns>The previous picture path, so the screen can delete a file it uploaded earlier.</returns>
    public string? ChangeRoomTypeImage(int roomTypeId, string? imagePath)
    {
        RoomType roomType = _rooms.GetRequiredType(roomTypeId);
        string? previous = roomType.ImagePath;
        roomType.ChangeImage(imagePath);
        _rooms.SaveType(roomType);
        return previous;
    }

    /// <summary>Rooms for the booking form.</summary>
    public IReadOnlyList<RoomOption> GetRoomOptions()
    {
        return _query.GetRoomOptions();
    }

    /// <summary>Customers for the booking form.</summary>
    public IReadOnlyList<CustomerOption> GetCustomerOptions()
    {
        return _query.GetCustomerOptions();
    }

    /// <summary>
    /// Books a room (Q8). Steps: 1. read the customer (must exist); 2. read the room;
    /// 3. read the bookings still holding the room; 4. the room checks the dates are free;
    /// 5. create the booking, which checks the date order and fixes the price per night; 6. save it.
    /// </summary>
    /// <returns>The new booking, for the confirmation message.</returns>
    public Booking Book(int customerId, int roomId, DateTime checkInDate, DateTime checkOutDate, int employeeId, DateTime now)
    {
        Customer customer = _customers.GetRequired(customerId);
        Room room = _rooms.GetRequired(roomId);
        IReadOnlyList<Booking> blocking = _bookings.GetBlockingBookings(roomId);
        room.EnsureAvailable(checkInDate, checkOutDate, blocking);
        Booking booking = new(_bookings.NextId(), customer.Id, room, checkInDate, checkOutDate, employeeId, now);
        _bookings.Save(booking);
        return booking;
    }

    /// <summary>Check-in (Q8). Steps: 1. read the booking; 2. the booking checks status and date; 3. save it.</summary>
    public void CheckIn(int bookingId, DateTime now)
    {
        Booking booking = _bookings.GetRequired(bookingId);
        booking.CheckIn(now);
        _bookings.Save(booking);
    }

    /// <summary>
    /// Check-out (L3, Q8, Q9). Steps: 1. read the booking; 2. the booking moves to CheckedOut; 3. read the customer;
    /// 4. the customer's tier gives the points for the stay amount; 5. when there are points, the customer earns them
    /// (may move up a tier) and a ledger line is written; 6. save the booking and the customer.
    /// </summary>
    /// <returns>Points earned, 0 when the amount is too small to earn any.</returns>
    public int CheckOut(int bookingId, DateTime now)
    {
        Booking booking = _bookings.GetRequired(bookingId);
        booking.CheckOut(now);
        Customer customer = _customers.GetRequired(booking.CustomerId);
        int points = customer.Tier.PointsFor(booking.TotalAmount);
        if (points > 0)
        {
            customer.EarnPoints(points);
            _ledger.Add(PointTransaction.ForStay(_ledger.NextId(), customer.Id, points, booking.Id, now));
        }

        _bookings.Save(booking);
        _customers.Save(customer);
        return points;
    }

    /// <summary>Cancels a reservation (Q8). Steps: 1. read the booking; 2. the booking checks it is still Reserved; 3. save it.</summary>
    public void Cancel(int bookingId)
    {
        Booking booking = _bookings.GetRequired(bookingId);
        booking.Cancel();
        _bookings.Save(booking);
    }
}
