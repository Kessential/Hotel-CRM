using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads and writes the hotel service catalogue (<c>hotel_services</c>) and the usages (<c>service_usages</c>). A
/// service has no rule that depends on time or on other rows, so its constructor rebuilds it. Usages are only
/// written here; they are read back as <see cref="ServiceUsageRow"/> (the stay detail), never as <c>ServiceUsage</c>.
/// </summary>
public sealed class HotelServiceRepository : IHotelServiceRepository
{
    private const string SelectService = """
        SELECT Id, Name, Category, Price, IsActive
        FROM hotel_services
        """;

    private const string InsertService = """
        INSERT INTO hotel_services (Name, Category, Price, IsActive)
        VALUES ($name, $category, $price, $isActive)
        RETURNING Id;
        """;

    private const string UpdateService = """
        UPDATE hotel_services
        SET Name = $name, Category = $category, Price = $price, IsActive = $isActive
        WHERE Id = $id;
        """;

    private const string InsertUsage = """
        INSERT INTO service_usages (BookingId, ServiceId, Quantity, UnitPrice, UsedAt, RecordedById)
        VALUES ($bookingId, $serviceId, $quantity, $unitPrice, $usedAt, $recordedById)
        RETURNING Id;
        """;

    private const string SelectUsages = """
        SELECT u.Id, u.ServiceId, s.Name AS ServiceName, s.Category, u.Quantity, u.UnitPrice, u.UsedAt
        FROM service_usages u
        JOIN hotel_services s ON s.Id = u.ServiceId
        WHERE u.BookingId = $bookingId
        ORDER BY u.UsedAt, u.Id;
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public HotelServiceRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public IReadOnlyList<HotelService> GetAll()
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectService + " ORDER BY Id;");
        return ReadServices(command);
    }

    /// <inheritdoc />
    public HotelService? FindById(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectService + " WHERE Id = $id;");
        command.AddParameter("$id", id);
        return ReadServices(command).SingleOrDefault();
    }

    /// <inheritdoc />
    public int Add(HotelService service)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertService);
        AddServiceFields(command, service);
        return Convert.ToInt32(Run(command, scalar: true, $"Không lưu được dịch vụ \"{service.Name}\"."));
    }

    /// <inheritdoc />
    public void Update(HotelService service)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(UpdateService);
        command.AddParameter("$id", service.Id);
        AddServiceFields(command, service);
        Run(command, scalar: false, $"Không lưu được dịch vụ \"{service.Name}\".");
    }

    /// <inheritdoc />
    public int AddUsage(ServiceUsage usage)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertUsage);
        command.AddParameter("$bookingId", usage.BookingId);
        command.AddParameter("$serviceId", usage.ServiceId);
        command.AddParameter("$quantity", usage.Quantity);
        // INTEGER VND, as in the other repositories: a decimal would be stored as TEXT.
        command.AddParameter("$unitPrice", decimal.ToInt64(usage.UnitPrice));
        command.AddParameter("$usedAt", usage.UsedAt);
        command.AddParameter("$recordedById", usage.RecordedById);
        return Convert.ToInt32(Run(command, scalar: true, "Không lưu được lượt dùng dịch vụ."));
    }

    /// <inheritdoc />
    public IReadOnlyList<ServiceUsageRow> GetUsagesByBooking(int bookingId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectUsages);
        command.AddParameter("$bookingId", bookingId);
        try
        {
            var rows = new List<ServiceUsageRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new ServiceUsageRow(
                    reader.GetInt32("Id"),
                    reader.GetInt32("ServiceId"),
                    reader.GetString("ServiceName"),
                    reader.GetString("Category"),
                    reader.GetInt32("Quantity"),
                    reader.GetInt64(reader.GetOrdinal("UnitPrice")),
                    reader.GetDateTime("UsedAt")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được các dịch vụ khách đã dùng.", exception);
        }
    }

    // The price column is INTEGER VND, so it is passed as a whole number (Microsoft.Data.Sqlite would store a
    // decimal as TEXT).
    private static void AddServiceFields(SqliteCommand command, HotelService service)
    {
        command.AddParameter("$name", service.Name);
        command.AddParameter("$category", service.Category);
        command.AddParameter("$price", decimal.ToInt64(service.Price));
        command.AddParameter("$isActive", service.IsActive ? 1 : 0);
    }

    // One place for the write error: a name already used is the usual cause.
    private static object? Run(SqliteCommand command, bool scalar, string message)
    {
        try
        {
            return scalar ? command.ExecuteScalar() : command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException(message, exception);
        }
    }

    private static List<HotelService> ReadServices(SqliteCommand command)
    {
        try
        {
            var services = new List<HotelService>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                services.Add(new HotelService(
                    reader.GetInt32("Id"),
                    reader.GetString("Name"),
                    reader.GetString("Category"),
                    reader.GetInt64(reader.GetOrdinal("Price")),
                    reader.GetInt32("IsActive") == 1));
            }

            return services;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được danh mục dịch vụ khách sạn.", exception);
        }
    }
}
