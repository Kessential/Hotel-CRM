using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>Reads bookings from <c>bookings</c>; for now the stay list of the survey page only.</summary>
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
}
