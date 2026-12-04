using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads employees from the <c>employees</c> table, together with their department in the same query.
/// The sample repository for the other tables: SQL with parameters only, commands from
/// <see cref="UnitOfWork.CreateCommand"/>, columns read by name, entities rebuilt with <c>Restore</c>,
/// and <see cref="SqliteException"/> turned into <see cref="DataAccessException"/>.
/// </summary>
public sealed class EmployeeRepository : IEmployeeRepository
{
    // One query for both lookups: the department comes with the employee (JOIN), not in a second query.
    // Only constant SQL is appended to it; every value goes in a $parameter.
    private const string SelectEmployee = """
        SELECT e.Id, e.Username, e.PasswordHash, e.Salt, e.FullName, e.Phone, e.Email, e.Role, e.IsActive,
               d.Id AS DepartmentId, d.Code AS DepartmentCode, d.Name AS DepartmentName
        FROM employees e
        JOIN departments d ON d.Id = e.DepartmentId
        """;

    // Appended to SelectEmployee by the two agent lookups. With $agentRole bound to Agent, Map builds an
    // Agent for every row they read.
    private const string WhereActiveAgent = " WHERE e.Role = $agentRole AND e.IsActive = 1";

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public EmployeeRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public Employee? FindById(int id)
    {
        return FindOne(SelectEmployee + " WHERE e.Id = $id;", "$id", id);
    }

    /// <inheritdoc />
    public Employee? FindByUsername(string username)
    {
        // employees.Username is declared COLLATE NOCASE, so "=" ignores case and uses its UNIQUE index.
        return FindOne(SelectEmployee + " WHERE e.Username = $username;", "$username", username);
    }

    /// <inheritdoc />
    public Agent? FindActiveAgentById(int id)
    {
        return FindAgents(" AND e.Id = $value;", id).SingleOrDefault();
    }

    /// <inheritdoc />
    public IReadOnlyList<Agent> FindActiveAgents(string departmentCode)
    {
        return FindAgents(" AND d.Code = $value;", departmentCode);
    }

    private List<Agent> FindAgents(string condition, object value)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectEmployee + WhereActiveAgent + condition);
        command.AddParameter("$agentRole", nameof(EmployeeRole.Agent));
        command.AddParameter("$value", value);
        try
        {
            var agents = new List<Agent>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                // The cast cannot fail: the WHERE clause keeps only rows that Map builds as Agent.
                agents.Add((Agent)Map(reader));
            }

            return agents;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu nhân viên.", exception);
        }
    }

    private Employee? FindOne(string sql, string parameterName, object value)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(sql);
        command.Parameters.AddWithValue(parameterName, value);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu nhân viên.", exception);
        }
    }

    private static Employee Map(SqliteDataReader reader)
    {
        Department department = Department.Restore(
            reader.GetInt32(reader.GetOrdinal("DepartmentId")),
            reader.GetString(reader.GetOrdinal("DepartmentCode")),
            reader.GetString(reader.GetOrdinal("DepartmentName")));

        int id = reader.GetInt32(reader.GetOrdinal("Id"));
        string fullName = reader.GetString(reader.GetOrdinal("FullName"));
        string phone = reader.GetString(reader.GetOrdinal("Phone"));
        string email = reader.GetString(reader.GetOrdinal("Email"));
        string username = reader.GetString(reader.GetOrdinal("Username"));
        string passwordHash = reader.GetString(reader.GetOrdinal("PasswordHash"));
        string salt = reader.GetString(reader.GetOrdinal("Salt"));
        bool isActive = reader.GetInt64(reader.GetOrdinal("IsActive")) == 1;
        EmployeeRole role = Enum.Parse<EmployeeRole>(reader.GetString(reader.GetOrdinal("Role")));

        // The four roles are fixed by the CHECK on employees.Role and by the permission matrix, so a
        // switch here is not an extension point (unlike ticket types, which use registered factories).
        return role switch
        {
            EmployeeRole.Administrator => Administrator.Restore(
                id, fullName, phone, email, username, passwordHash, salt, department, isActive),
            EmployeeRole.Manager => Manager.Restore(
                id, fullName, phone, email, username, passwordHash, salt, department, isActive),
            EmployeeRole.Agent => Agent.Restore(
                id, fullName, phone, email, username, passwordHash, salt, department, isActive),
            EmployeeRole.Receptionist => Receptionist.Restore(
                id, fullName, phone, email, username, passwordHash, salt, department, isActive),
            // Required by the compiler for values outside the enum; the CHECK on Role never lets one through.
            _ => throw new NotSupportedException($"Vai trò {role} không có lớp nhân viên tương ứng."),
        };
    }
}
