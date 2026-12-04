using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>Reads departments from <c>departments</c>.</summary>
public sealed class DepartmentRepository : IDepartmentRepository
{
    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public DepartmentRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public Department? FindByCode(string code)
    {
        // Code is UNIQUE, so the lookup uses its index and returns at most one row.
        using SqliteCommand command =
            _unitOfWork.CreateCommand("SELECT Id, Code, Name FROM departments WHERE Code = $code;");
        command.AddParameter("$code", code);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            return reader.Read()
                ? Department.Restore(reader.GetInt32("Id"), reader.GetString("Code"), reader.GetString("Name"))
                : null;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phòng ban.", exception);
        }
    }
}
