using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.BLL.Services;

/// <summary>
/// The 360 profile of one customer (frm201 detail page): the customer, the four tabs and the figures above them.
/// The stay figures are computed from <see cref="Bookings"/> when read, so nothing is stored twice.
/// </summary>
public sealed record CustomerProfile(
    Customer Customer,
    IReadOnlyList<BookingRow> Bookings,
    IReadOnlyList<CustomerInteractionRow> Interactions,
    IReadOnlyList<PointLedgerRow> Ledger,
    int PointBalance,
    IReadOnlyList<CustomerTicket> Tickets)
{
    /// <summary>Number of completed stays (checked out).</summary>
    public int StayCount => CompletedStays.Count();

    /// <summary>Total amount of the completed stays, at the price per night fixed on each booking.</summary>
    public decimal TotalSpent => CompletedStays.Sum(booking => booking.Amount);

    private IEnumerable<BookingRow> CompletedStays =>
        Bookings.Where(booking => booking.Status == BookingStatus.CheckedOut);
}
