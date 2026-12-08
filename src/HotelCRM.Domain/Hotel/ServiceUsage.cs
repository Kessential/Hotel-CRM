using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Hotel;

/// <summary>
/// One time a guest used a hotel service during a stay: which booking, which service, how many units, and the
/// price per unit at that moment. Never changed after it is recorded; made by <see cref="HotelService.RecordUsage"/>.
/// </summary>
public sealed class ServiceUsage : IEntity
{
    // Only HotelService.RecordUsage builds a usage. It checks the quantity, the only field a person types; the
    // price and the ids come from the catalogue and the booking. The DAL never rebuilds one: it reads
    // ServiceUsageRow for the stay detail.
    internal ServiceUsage(
        int id, int bookingId, int serviceId, int quantity, decimal unitPrice, DateTime usedAt, int recordedById)
    {
        if (quantity <= 0)
        {
            throw new ValidationException("Số lượng dịch vụ phải lớn hơn 0.");
        }

        Id = id;
        BookingId = bookingId;
        ServiceId = serviceId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        UsedAt = usedAt;
        RecordedById = recordedById;
    }

    /// <inheritdoc />
    public int Id { get; }

    /// <summary>Id of the stay the service was used in (reference by Id, not by object).</summary>
    public int BookingId { get; }

    /// <summary>Id of the hotel service used.</summary>
    public int ServiceId { get; }

    /// <summary>Units used; greater than 0.</summary>
    public int Quantity { get; }

    /// <summary>Price of one unit in VND when it was used: a historical copy of <see cref="HotelService.Price"/>.</summary>
    public decimal UnitPrice { get; }

    /// <summary>When the use was recorded.</summary>
    public DateTime UsedAt { get; }

    /// <summary>Id of the employee who recorded it.</summary>
    public int RecordedById { get; }

    /// <summary>Amount of this usage in VND: units times the price at the time.</summary>
    public decimal Total => Quantity * UnitPrice;
}
