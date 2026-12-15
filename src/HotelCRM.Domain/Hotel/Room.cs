using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Hotel;

/// <summary>A physical room of the hotel. Decides whether it is free for a date range (Q8).</summary>
public sealed class Room : IEntity
{
    /// <summary>Creates a room and registers it in its room type.</summary>
    /// <param name="id">Id assigned by the room repository.</param>
    /// <param name="number">Room number shown to staff and guests, for example "305"; required.</param>
    /// <param name="floor">Floor the room is on; must be greater than 0.</param>
    /// <param name="roomType">Category and current price of the room.</param>
    /// <exception cref="ValidationException">The number is empty or the floor is not positive.</exception>
    public Room(int id, string number, int floor, RoomType roomType)
    {
        ArgumentNullException.ThrowIfNull(roomType);
        if (string.IsNullOrWhiteSpace(number))
        {
            throw new ValidationException("Số phòng không được để trống.");
        }

        if (floor <= 0)
        {
            throw new ValidationException("Tầng phải lớn hơn 0.");
        }

        Id = id;
        Number = number.Trim();
        Floor = floor;
        RoomType = roomType;
        roomType.AddRoom(this);
    }

    /// <summary>Identifier assigned by the repository.</summary>
    public int Id { get; }

    /// <summary>Room number; never empty.</summary>
    public string Number { get; }

    /// <summary>Floor the room is on.</summary>
    public int Floor { get; }

    /// <summary>Category and current price of the room.</summary>
    public RoomType RoomType { get; }

    /// <summary>
    /// The room charge of a stay booked now: the booked nights times the current price of the room type, the same
    /// amount <see cref="Booking.TotalAmount"/> gives once the booking fixes that price. Shown before booking.
    /// </summary>
    /// <param name="checkInDate">First night; the time of day is ignored.</param>
    /// <param name="checkOutDate">Departure day; the time of day is ignored.</param>
    /// <exception cref="ValidationException">The check-out date is not after the check-in date.</exception>
    public decimal PriceFor(DateTime checkInDate, DateTime checkOutDate)
    {
        Booking.EnsureValidDates(checkInDate, checkOutDate);
        return (checkOutDate.Date - checkInDate.Date).Days * RoomType.PricePerNight;
    }

    /// <summary>
    /// Q8: whether the room is free for the nights from <paramref name="checkInDate"/> up to, but not including,
    /// <paramref name="checkOutDate"/>. Only bookings of this room that still block it (Reserved or CheckedIn)
    /// count, so a cancelled booking frees its dates. Ranges are half-open, so a guest may check in on the
    /// day another one checks out. A guest still in the room after the check-out day holds it through tonight
    /// (<see cref="Booking.HoldsRoomUntil"/>).
    /// </summary>
    /// <param name="checkInDate">First night of the requested stay.</param>
    /// <param name="checkOutDate">Departure day of the requested stay.</param>
    /// <param name="bookings">Existing bookings; bookings of other rooms are ignored.</param>
    /// <param name="today">The current day, from the clock: decides whether a guest is past the check-out day.</param>
    public bool IsAvailable(DateTime checkInDate, DateTime checkOutDate, IEnumerable<Booking> bookings, DateTime today)
    {
        return FindConflict(checkInDate, checkOutDate, bookings, today) is null;
    }

    /// <summary>Q8: stops a booking that would overlap a booking still holding this room.</summary>
    /// <param name="checkInDate">First night of the requested stay.</param>
    /// <param name="checkOutDate">Departure day of the requested stay.</param>
    /// <param name="bookings">Existing bookings; bookings of other rooms are ignored.</param>
    /// <param name="today">The current day, from the clock: decides whether a guest is past the check-out day.</param>
    /// <exception cref="BusinessRuleException">
    /// The room is booked for part of the requested dates, or a guest past the check-out day is still in it; the
    /// message gives the dates of that booking.
    /// </exception>
    public void EnsureAvailable(DateTime checkInDate, DateTime checkOutDate, IEnumerable<Booking> bookings, DateTime today)
    {
        if (FindConflict(checkInDate, checkOutDate, bookings, today) is not { } conflict)
        {
            return;
        }

        // The booked dates of an overdue guest are already past, so they would not explain the refusal.
        throw new BusinessRuleException(conflict.IsOverdue(today)
            ? $"Phòng {Number} còn khách ở quá ngày trả phòng {conflict.CheckOutDate:dd/MM/yyyy} (đặt phòng {conflict.Id}). Trả phòng cho khách này trước."
            : $"Phòng {Number} đã có đặt phòng từ {conflict.CheckInDate:dd/MM/yyyy} đến {conflict.CheckOutDate:dd/MM/yyyy}.");
    }

    /// <summary>
    /// Q8: stops a check-in while another guest is still in this room. A booking made for later nights is valid when it
    /// is taken (<see cref="EnsureAvailable"/>), but the guest before it may not have been checked out by then.
    /// </summary>
    /// <param name="bookings">Bookings as stored, with the one being checked in still Reserved; other rooms are ignored.</param>
    /// <exception cref="BusinessRuleException">A booking of this room is CheckedIn.</exception>
    public void EnsureVacant(IEnumerable<Booking> bookings)
    {
        if (bookings.FirstOrDefault(b => b.RoomId == Id && b.Status == BookingStatus.CheckedIn) is { } occupant)
        {
            throw new BusinessRuleException(
                $"Phòng {Number} còn khách đang ở (đặt phòng {occupant.Id}). Trả phòng cho khách này trước.");
        }
    }

    /// <summary>No two rooms share a number. The service looks the number up; this class decides.</summary>
    /// <param name="numberTaken">Whether another room already uses <see cref="Number"/>.</param>
    /// <exception cref="BusinessRuleException">The number is taken.</exception>
    public void EnsureNumberUnique(bool numberTaken)
    {
        if (numberTaken)
        {
            throw new BusinessRuleException($"Số phòng {Number} đã được dùng.");
        }
    }

    /// <summary>Returns the room number, so the room can be shown directly in lists.</summary>
    public override string ToString()
    {
        return Number;
    }

    /// <summary>
    /// First blocking booking of this room that overlaps the range, or null. Two ranges overlap when each
    /// starts before the other ends; the existing booking ends when it stops holding the room. A range whose
    /// check-out is not after its check-in overlaps nothing, so that date error is reported by the
    /// <see cref="Booking"/> constructor, not as a double booking.
    /// </summary>
    private Booking? FindConflict(
        DateTime checkInDate, DateTime checkOutDate, IEnumerable<Booking> bookings, DateTime today)
    {
        DateTime start = checkInDate.Date;
        DateTime end = checkOutDate.Date;

        return bookings.FirstOrDefault(b => b.RoomId == Id
            && b.BlocksRoom
            && start < b.HoldsRoomUntil(today)
            && b.CheckInDate < end);
    }
}
