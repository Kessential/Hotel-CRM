using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads and writes bookings in <c>bookings</c>. Saved bookings are rebuilt with <see cref="Booking.Restore"/>, so
/// the status and the price fixed at booking time come back as stored. Grids read rows in one JOIN.
/// </summary>
public sealed class BookingRepository : IBookingRepository
{
    // One JOIN for the whole list: the survey grid shows many stays and must not query once per row.
    private const string SelectStaySummaries = """
        SELECT b.Id AS BookingId, b.CustomerId, c.FullName AS CustomerName, r.Number AS RoomNumber,
               b.CheckInDate, b.CheckOutDate
        FROM bookings b
        JOIN customers c ON c.Id = b.CustomerId
        JOIN rooms r ON r.Id = b.RoomId
        WHERE b.Id IN (SELECT value FROM json_each($ids))
        ORDER BY b.Id;
        """;

    private const string SelectBooking = """
        SELECT Id, CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status, CreatedById, CreatedAt,
               CheckedInAt, CheckedOutAt
        FROM bookings
        """;

    // Q8 first cut, deliberately wider than the rule: every status, and both ends of the range included. Which
    // bookings really block the room (Reserved or CheckedIn, half-open [check-in, check-out)) is decided by
    // Room.FindConflict in the Domain, so the rule is written in one place only. Dates are 'yyyy-MM-dd' text, so
    // comparing them as text compares them in time order.
    // A guest still checked in may be past the check-out day and so still hold the room (Q8,
    // Booking.HoldsRoomUntil): such a stay is read whatever its check-out day.
    private const string WhereTouchesDates = """
         WHERE CheckInDate <= $checkOutDate AND (CheckOutDate >= $checkInDate OR Status = $checkedIn)
           AND ($roomId IS NULL OR RoomId = $roomId)
         ORDER BY RoomId, CheckInDate;
        """;

    // Nights from the two dates; Amount uses the price fixed at booking time (RatePerNight), never the current price.
    private const string SelectRows = """
        SELECT b.Id, b.CustomerId, c.FullName AS CustomerName, b.RoomId, r.Number AS RoomNumber,
               t.Name AS RoomTypeName, b.CheckInDate, b.CheckOutDate,
               CAST(julianday(b.CheckOutDate) - julianday(b.CheckInDate) AS INTEGER) AS Nights,
               b.RatePerNight,
               b.RatePerNight * CAST(julianday(b.CheckOutDate) - julianday(b.CheckInDate) AS INTEGER) AS Amount,
               b.Status
        FROM bookings b
        JOIN customers c ON c.Id = b.CustomerId
        JOIN rooms r ON r.Id = b.RoomId
        JOIN room_types t ON t.Id = r.RoomTypeId
        """;

    // Filter bar of frm203; a NULL parameter switches its condition off, so the statement text never changes.
    // From/To keep the stays that share at least one day with the range: a stay [in, out) has nights from "in" to
    // the day before "out".
    private const string WhereFilter = """
         WHERE ($from IS NULL OR b.CheckOutDate > $from)
           AND ($to IS NULL OR b.CheckInDate <= $to)
           AND ($status IS NULL OR b.Status = $status)
           AND ($pattern IS NULL OR hc_fold(c.FullName) LIKE hc_fold($pattern) ESCAPE '\' OR c.Phone LIKE $pattern ESCAPE '\')
        """;

    // Allow-list of sort keys (property names of BookingRow) to SQL; any other key sorts by Id.
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(BookingRow.Id)] = "b.Id",
        [nameof(BookingRow.CustomerName)] = "c.FullName",
        [nameof(BookingRow.RoomNumber)] = "r.Number",
        [nameof(BookingRow.RoomTypeName)] = "t.Name",
        [nameof(BookingRow.CheckInDate)] = "b.CheckInDate",
        [nameof(BookingRow.CheckOutDate)] = "b.CheckOutDate",
        [nameof(BookingRow.Nights)] = "Nights",
        [nameof(BookingRow.RatePerNight)] = "b.RatePerNight",
        [nameof(BookingRow.Amount)] = "Amount",
        [nameof(BookingRow.Status)] = "b.Status",
    };

    private const string InsertBooking = """
        INSERT INTO bookings (CustomerId, RoomId, CheckInDate, CheckOutDate, RatePerNight, Status, CreatedById,
                              CreatedAt, CheckedInAt, CheckedOutAt)
        VALUES ($customerId, $roomId, $checkInDate, $checkOutDate, $ratePerNight, $status, $createdById,
                $createdAt, $checkedInAt, $checkedOutAt)
        RETURNING Id;
        """;

    // Only what CheckIn, CheckOut and Cancel change. Dates, room and price are fixed once booked (Q8).
    private const string UpdateBooking = """
        UPDATE bookings SET Status = $status, CheckedInAt = $checkedInAt, CheckedOutAt = $checkedOutAt WHERE Id = $id;
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public BookingRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public IReadOnlyList<StaySummary> GetStaySummaries(IReadOnlyCollection<int> bookingIds)
    {
        if (bookingIds.Count == 0)
        {
            return [];
        }

        using SqliteCommand command = _unitOfWork.CreateCommand(SelectStaySummaries);
        command.AddIdList("$ids", bookingIds);
        try
        {
            var stays = new List<StaySummary>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                stays.Add(new StaySummary(
                    reader.GetInt32("BookingId"),
                    reader.GetInt32("CustomerId"),
                    reader.GetString("CustomerName"),
                    reader.GetString("RoomNumber"),
                    reader.GetDate("CheckInDate"),
                    reader.GetDate("CheckOutDate")));
            }

            return stays;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu đặt phòng.", exception);
        }
    }

    /// <inheritdoc />
    public Booking? FindById(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectBooking + " WHERE Id = $id;");
        command.AddParameter("$id", id);
        return ReadBookings(command).SingleOrDefault();
    }

    /// <inheritdoc />
    public IReadOnlyList<Booking> FindForDates(DateTime checkInDate, DateTime checkOutDate, int? roomId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectBooking + WhereTouchesDates);
        command.AddDateParameter("$checkInDate", checkInDate);
        command.AddDateParameter("$checkOutDate", checkOutDate);
        command.AddParameter("$roomId", roomId);
        command.AddParameter("$checkedIn", nameof(BookingStatus.CheckedIn));
        return ReadBookings(command);
    }

    /// <inheritdoc />
    public bool HasAnyForCustomer(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(
            "SELECT EXISTS (SELECT 1 FROM bookings WHERE CustomerId = $customerId);");
        command.AddParameter("$customerId", customerId);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar()) == 1;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu đặt phòng.", exception);
        }
    }

    /// <inheritdoc />
    public PagedResult<BookingRow> SearchPage(BookingFilter filter, PageRequest page)
    {
        // Two statements, as for customers: the total counts every match even when the page is past the end.
        using SqliteCommand count = _unitOfWork.CreateCommand("""
            SELECT COUNT(*) FROM bookings b JOIN customers c ON c.Id = b.CustomerId
            """ + WhereFilter + ";");
        count.AddFoldFunction();
        AddFilter(count, filter);

        string sortColumn = page.Sort is not null && SortColumns.TryGetValue(page.Sort, out string? column)
            ? column
            : "b.Id";
        string direction = page.Descending ? "DESC" : "ASC";
        // sortColumn and direction come from the allow-list above, never from the request text.
        using SqliteCommand select = _unitOfWork.CreateCommand(
            SelectRows + WhereFilter + $" ORDER BY {sortColumn} {direction}, b.Id LIMIT $size OFFSET $skip;");
        AddFilter(select, filter);
        select.AddParameter("$size", page.Size);
        select.AddParameter("$skip", page.Skip);

        try
        {
            int total = Convert.ToInt32(count.ExecuteScalar());
            return new PagedResult<BookingRow>(ReadRows(select), total, page);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được danh sách đặt phòng.", exception);
        }
    }

    /// <inheritdoc />
    public BookingRow? FindRow(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectRows + " WHERE b.Id = $id;");
        command.AddParameter("$id", id);
        try
        {
            return ReadRows(command).SingleOrDefault();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được đặt phòng {id}.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<BookingRow> GetHomeBookings(DateTime today)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(
            SelectRows + " WHERE b.Status = $inHouse OR (b.Status = $reserved AND b.CheckInDate <= $today AND b.CheckOutDate > $today)" +
            " ORDER BY r.Number, b.Id;");
        command.AddParameter("$inHouse", nameof(BookingStatus.CheckedIn));
        command.AddParameter("$reserved", nameof(BookingStatus.Reserved));
        command.AddDateParameter("$today", today);
        try
        {
            return ReadRows(command);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được danh sách lưu trú trên trang chính.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<BookingRow> GetByCustomer(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(
            SelectRows + " WHERE b.CustomerId = $customerId ORDER BY b.CheckInDate DESC, b.Id DESC;");
        command.AddParameter("$customerId", customerId);
        try
        {
            return ReadRows(command);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được lưu trú của khách hàng {customerId}.", exception);
        }
    }

    /// <inheritdoc />
    public int Add(Booking booking)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertBooking);
        command.AddParameter("$customerId", booking.CustomerId);
        command.AddParameter("$roomId", booking.RoomId);
        command.AddDateParameter("$checkInDate", booking.CheckInDate);
        command.AddDateParameter("$checkOutDate", booking.CheckOutDate);
        // INTEGER VND column: a decimal parameter would be stored as TEXT.
        command.AddParameter("$ratePerNight", decimal.ToInt64(booking.RatePerNight));
        command.AddParameter("$status", booking.Status.ToString());
        command.AddParameter("$createdById", booking.CreatedById);
        command.AddParameter("$createdAt", booking.CreatedAt);
        command.AddParameter("$checkedInAt", booking.CheckedInAt);
        command.AddParameter("$checkedOutAt", booking.CheckedOutAt);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lưu được đặt phòng mới.", exception);
        }
    }

    /// <inheritdoc />
    public void Update(Booking booking)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(UpdateBooking);
        command.AddParameter("$id", booking.Id);
        command.AddParameter("$status", booking.Status.ToString());
        command.AddParameter("$checkedInAt", booking.CheckedInAt);
        command.AddParameter("$checkedOutAt", booking.CheckedOutAt);
        try
        {
            // No "0 rows" check: the service loaded this booking in the same transaction, and bookings are never deleted.
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không lưu được đặt phòng {booking.Id}.", exception);
        }
    }

    private static void AddFilter(SqliteCommand command, BookingFilter filter)
    {
        command.AddDateParameter("$from", filter.From);
        command.AddDateParameter("$to", filter.To);
        command.AddParameter("$status", filter.Status?.ToString());
        if (string.IsNullOrWhiteSpace(filter.CustomerKeyword))
        {
            command.AddParameter("$pattern", null);
        }
        else
        {
            command.AddContainsPattern("$pattern", filter.CustomerKeyword);
        }
    }

    private static List<Booking> ReadBookings(SqliteCommand command)
    {
        try
        {
            var bookings = new List<Booking>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                bookings.Add(Booking.Restore(
                    reader.GetInt32("Id"),
                    reader.GetInt32("CustomerId"),
                    reader.GetInt32("RoomId"),
                    reader.GetDate("CheckInDate"),
                    reader.GetDate("CheckOutDate"),
                    reader.GetInt64(reader.GetOrdinal("RatePerNight")),
                    Enum.Parse<BookingStatus>(reader.GetString("Status")),
                    reader.GetInt32("CreatedById"),
                    reader.GetDateTime("CreatedAt"),
                    reader.GetNullableDateTime("CheckedInAt"),
                    reader.GetNullableDateTime("CheckedOutAt")));
            }

            return bookings;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu đặt phòng.", exception);
        }
    }

    // Called inside the caller's try, so a SqliteException here becomes the caller's own message.
    private static List<BookingRow> ReadRows(SqliteCommand command)
    {
        var rows = new List<BookingRow>();
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new BookingRow(
                reader.GetInt32("Id"),
                reader.GetInt32("CustomerId"),
                reader.GetString("CustomerName"),
                reader.GetInt32("RoomId"),
                reader.GetString("RoomNumber"),
                reader.GetString("RoomTypeName"),
                reader.GetDate("CheckInDate"),
                reader.GetDate("CheckOutDate"),
                reader.GetInt32("Nights"),
                reader.GetInt64(reader.GetOrdinal("RatePerNight")),
                reader.GetInt64(reader.GetOrdinal("Amount")),
                Enum.Parse<BookingStatus>(reader.GetString("Status"))));
        }

        return rows;
    }
}
