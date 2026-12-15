using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>Reads and writes departments in <c>departments</c>.</summary>
public sealed class DepartmentRepository : IDepartmentRepository
{
    private const string SelectDepartment = "SELECT Id, Code, Name FROM departments";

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
        return FindOne(SelectDepartment + " WHERE Code = $value;", code);
    }

    /// <inheritdoc />
    public Department? FindById(int id)
    {
        return FindOne(SelectDepartment + " WHERE Id = $value;", id);
    }

    /// <inheritdoc />
    public Department? FindByName(string name)
    {
        return FindOne(SelectDepartment + " WHERE Name = $value;", name);
    }

    /// <inheritdoc />
    public IReadOnlyList<Department> GetAll()
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectDepartment + " ORDER BY Id;");
        try
        {
            var departments = new List<Department>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                departments.Add(Map(reader));
            }

            return departments;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phòng ban.", exception);
        }
    }

    /// <inheritdoc />
    public int Add(Department department)
    {
        using SqliteCommand command =
            _unitOfWork.CreateCommand("INSERT INTO departments (Code, Name) VALUES ($code, $name) RETURNING Id;");
        command.AddParameter("$code", department.Code);
        command.AddParameter("$name", department.Name);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lưu được phòng ban mới.", exception);
        }
    }

    /// <inheritdoc />
    public void Update(Department department)
    {
        // Only the name: the code is fixed once the department exists (Department.Rename).
        using SqliteCommand command = _unitOfWork.CreateCommand("UPDATE departments SET Name = $name WHERE Id = $id;");
        command.AddParameter("$id", department.Id);
        command.AddParameter("$name", department.Name);
        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không lưu được phòng ban {department.Code}.", exception);
        }
    }

    private Department? FindOne(string sql, object value)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(sql);
        command.AddParameter("$value", value);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phòng ban.", exception);
        }
    }

    private static Department Map(SqliteDataReader reader)
    {
        return Department.Restore(reader.GetInt32("Id"), reader.GetString("Code"), reader.GetString("Name"));
    }
}
