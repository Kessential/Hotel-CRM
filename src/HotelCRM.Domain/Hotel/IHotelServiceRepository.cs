namespace HotelCRM.Domain.Hotel;

/// <summary>
/// Reads and writes the hotel service catalogue in <c>hotel_services</c> and the guests' use of it in
/// <c>service_usages</c>. Implemented by the DAL (<c>HotelServiceRepository</c>). A usage is only added, never
/// changed or deleted.
/// </summary>
public interface IHotelServiceRepository
{
    /// <summary>
    /// Every service, inactive ones too, in the order they were added. The catalogue is a short list that the
    /// page shows whole, grouped by <see cref="HotelService.Category"/>, so it is read in one query without paging.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<HotelService> GetAll();

    /// <summary>Returns the service with the given Id, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    HotelService? FindById(int id);

    /// <summary>Saves a new service and returns the Id SQLite gave it; <see cref="HotelService.Id"/> is ignored.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written, for example the name is already used.</exception>
    int Add(HotelService service);

    /// <summary>
    /// Writes the name, group, price and active flag of an existing service. Usages already recorded keep the
    /// price they copied, so a new price applies to later usages only.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written, for example the name is already used.</exception>
    void Update(HotelService service);

    /// <summary>Saves a new usage and returns the Id SQLite gave it; <see cref="ServiceUsage.Id"/> is ignored.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written.</exception>
    int AddUsage(ServiceUsage usage);

    /// <summary>
    /// The services used in one stay, in time order, each with its service name and group, in one JOIN query;
    /// empty when there is none.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<ServiceUsageRow> GetUsagesByBooking(int bookingId);
}
