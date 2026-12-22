using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// The services the hotel sells to guests in the house (laundry, spa, breakfast, pick-up): the catalogue and the
/// record of a guest using one. Every method that writes checks the permission on its first line (Q6), then looks up
/// and writes inside one transaction; the rules themselves are decided by <see cref="HotelService"/>.
/// </summary>
public sealed class HotelServiceService
{
    private readonly IHotelServiceRepository _services;
    private readonly IBookingRepository _bookings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Creates the service on the request's repositories and unit of work.</summary>
    public HotelServiceService(
        IHotelServiceRepository services,
        IBookingRepository bookings,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _services = services;
        _bookings = bookings;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>The service catalogue, inactive services too; every role may read.</summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<HotelService> GetCatalog()
    {
        return _services.GetAll();
    }

    /// <summary>The services used in one stay, in time order; every role may read.</summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<ServiceUsageRow> GetUsages(int bookingId)
    {
        return _services.GetUsagesByBooking(bookingId);
    }

    /// <summary>
    /// Adds a service to the catalogue, or edits one when <paramref name="id"/> is given:
    /// 1. <c>actor.EnsureCanManageCatalogs()</c>;
    /// 2. when editing, finds the service;
    /// 3. builds it, which checks the fields;
    /// 4. looks up whether another service uses the name, ignoring letter case, and lets the service refuse it;
    /// 5. saves it. A new price applies to later usages only, since a usage keeps its own.
    /// </summary>
    /// <returns>The Id of the saved service.</returns>
    /// <exception cref="AuthorizationException">The actor may not edit the catalogues.</exception>
    /// <exception cref="ValidationException">The name or group is empty, or the price is not positive.</exception>
    /// <exception cref="BusinessRuleException">No service has this Id, or the name is taken.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public int SaveService(Employee actor, int? id, string name, string category, decimal price, bool isActive)
    {
        actor.EnsureCanManageCatalogs();

        return _unitOfWork.Execute(() =>
        {
            if (id is { } existingId)
            {
                FindService(existingId);
            }

            // Id 0 for a new service: no stored one has it, so the name lookup leaves nothing out.
            var service = new HotelService(id ?? 0, name, category, price, isActive);
            service.EnsureNameUnique(_services.GetAll().Any(other =>
                other.Id != service.Id && string.Equals(other.Name, service.Name, StringComparison.OrdinalIgnoreCase)));

            if (id is null)
            {
                return _services.Add(service);
            }

            _services.Update(service);
            return service.Id;
        });
    }

    /// <summary>
    /// Records that the guest of a stay used a service:
    /// 1. <c>actor.EnsureCanManageStays()</c>;
    /// 2. finds the booking and the service;
    /// 3. <see cref="HotelService.RecordUsage"/> checks that the guest is in the house, the service is still
    ///    offered and the quantity is positive, and copies the current price;
    /// 4. saves only if the booking still has the usage count shown on the form.
    /// </summary>
    /// <returns>The Id of the saved usage.</returns>
    /// <exception cref="AuthorizationException">The actor may not work on stays.</exception>
    /// <exception cref="ValidationException">The quantity is not positive.</exception>
    /// <exception cref="BusinessRuleException">
    /// No booking or service has this Id, the booking is not checked in, or the service is no longer offered.
    /// </exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public int RecordUsage(Employee actor, int bookingId, int serviceId, int quantity, int? expectedUsageCount)
    {
        actor.EnsureCanManageStays();

        return _unitOfWork.Execute(() =>
        {
            Booking booking = _bookings.FindById(bookingId)
                ?? throw new BusinessRuleException($"Không tìm thấy đặt phòng {bookingId}.");
            HotelService service = FindService(serviceId);

            ServiceUsage usage = service.RecordUsage(booking, quantity, _clock.Now, actor.Id);
            // Q14 allows repeated services. Only reject submissions based on an outdated list.
            if (_services.GetUsagesByBooking(bookingId).Count != expectedUsageCount)
            {
                throw new BusinessRuleException(
                    "Danh sách dịch vụ đã thay đổi. Tải lại trang và kiểm tra trước khi ghi thêm.");
            }

            return _services.AddUsage(usage);
        });
    }

    private HotelService FindService(int serviceId)
    {
        return _services.FindById(serviceId)
            ?? throw new BusinessRuleException($"Không tìm thấy dịch vụ {serviceId}.");
    }
}
