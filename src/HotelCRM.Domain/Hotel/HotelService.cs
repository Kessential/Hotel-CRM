using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Hotel;

/// <summary>
/// A service the hotel sells to a guest in the house (laundry, spa, breakfast, airport pick-up): one row of the
/// service catalogue with its current price. Decides whether a guest's use of it may be recorded.
/// </summary>
public sealed class HotelService : IEntity
{
    /// <summary>Creates a hotel service and checks its data.</summary>
    /// <param name="id">Id assigned by the service repository.</param>
    /// <param name="name">Display name, for example "Giặt ủi theo kg"; required.</param>
    /// <param name="category">Group the service is listed under, for example "Giặt ủi", "Spa"; required.</param>
    /// <param name="price">Price of one unit in VND; must be greater than 0.</param>
    /// <param name="isActive">Whether the hotel still offers the service.</param>
    /// <exception cref="ValidationException">Name or category is empty, or the price is not positive.</exception>
    public HotelService(int id, string name, string category, decimal price, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Tên dịch vụ không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new ValidationException("Nhóm dịch vụ không được để trống.");
        }

        if (price <= 0)
        {
            throw new ValidationException("Giá dịch vụ phải lớn hơn 0.");
        }

        Id = id;
        Name = name.Trim();
        Category = category.Trim();
        Price = price;
        IsActive = isActive;
    }

    /// <inheritdoc />
    public int Id { get; }

    /// <summary>Display name; never empty.</summary>
    public string Name { get; }

    /// <summary>Group the service is listed under; never empty.</summary>
    public string Category { get; }

    /// <summary>Current price of one unit in VND. A usage copies it into <see cref="ServiceUsage.UnitPrice"/>.</summary>
    public decimal Price { get; }

    /// <summary>Whether the hotel still offers the service. An old service is switched off, not deleted.</summary>
    public bool IsActive { get; }

    /// <summary>No two services share a name. The service layer looks the name up; this class decides.</summary>
    /// <param name="nameTaken">Whether another hotel service already uses <see cref="Name"/>.</param>
    /// <exception cref="BusinessRuleException">The name is taken.</exception>
    public void EnsureNameUnique(bool nameTaken)
    {
        if (nameTaken)
        {
            throw new BusinessRuleException($"Tên dịch vụ {Name} đã được dùng.");
        }
    }

    /// <summary>
    /// Records that the guest of <paramref name="booking"/> used this service. The guest must be in the house
    /// and the service still offered. The usage copies the current price, so a later price change does not touch it.
    /// </summary>
    /// <param name="booking">The stay the service is used in.</param>
    /// <param name="quantity">Units used; must be greater than 0.</param>
    /// <param name="now">Time of use, from the clock.</param>
    /// <param name="recordedById">Id of the employee who records it.</param>
    /// <returns>The new usage, not yet saved (Id 0).</returns>
    /// <exception cref="BusinessRuleException">The booking is not checked in, or the service is no longer offered.</exception>
    /// <exception cref="ValidationException">The quantity is not positive.</exception>
    public ServiceUsage RecordUsage(Booking booking, int quantity, DateTime now, int recordedById)
    {
        if (booking.Status != BookingStatus.CheckedIn)
        {
            throw new BusinessRuleException("Chỉ ghi nhận dịch vụ cho khách đang ở khách sạn.");
        }

        if (!IsActive)
        {
            throw new BusinessRuleException($"Dịch vụ {Name} đã ngừng cung cấp.");
        }

        return new ServiceUsage(0, booking.Id, Id, quantity, Price, now, recordedById);
    }

    /// <summary>Returns the display name, so the service can be shown directly in lists.</summary>
    public override string ToString()
    {
        return Name;
    }
}
