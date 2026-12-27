using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets.States;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads and writes employees in the <c>employees</c> table; an employee is read together with their department
/// in the same query.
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

    // frm101 figures: tickets are counted once per AssignedAgentId in the subquery, then LEFT JOINed to every
    // employee, so an employee without tickets gets 0 and the employee rows are not multiplied by tickets.
    // Unlike the Q2 load of TicketRepository, locked employees and every role are kept: a locked agent still
    // holds the tickets assigned to them until a manager reassigns them.
    private const string SelectWorkloads = """
        SELECT e.Id, e.DepartmentId, e.IsActive, COALESCE(t.ActiveCount, 0) AS ActiveCount
        FROM employees e
        LEFT JOIN (SELECT AssignedAgentId, COUNT(*) AS ActiveCount
                   FROM tickets
                   WHERE State IN ($open, $inProgress)
                   GROUP BY AssignedAgentId) t ON t.AssignedAgentId = e.Id
        ORDER BY e.Id;
        """;

    // IEmployeeDirectory: only the two columns a grid shows, for every Id of the list at once (json_each, see
    // SqliteExtras.AddIdList). No IsActive filter: a locked employee keeps their name on old rows.
    private const string SelectFullNames = """
        SELECT Id, FullName
        FROM employees
        WHERE Id IN (SELECT value FROM json_each($ids));
        """;

    private const string SelectContactClashes = """
        SELECT COALESCE(SUM(Phone = $phone), 0) AS PhoneCount,
               COALESCE(SUM(Email = $email COLLATE NOCASE), 0) AS EmailCount
        FROM employees
        WHERE Id <> $exceptId;
        """;

    private const string InsertEmployee = """
        INSERT INTO employees (Username, PasswordHash, Salt, FullName, Phone, Email, Role, DepartmentId, IsActive)
        VALUES ($username, $passwordHash, $salt, $fullName, $phone, $email, $role, $departmentId, $isActive)
        RETURNING Id;
        """;

    private const string UpdateEmployee = """
        UPDATE employees
        SET Username = $username, PasswordHash = $passwordHash, Salt = $salt, FullName = $fullName,
            Phone = $phone, Email = $email, Role = $role, DepartmentId = $departmentId, IsActive = $isActive
        WHERE Id = $id;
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
    public (bool PhoneTaken, bool EmailTaken) FindContactClashes(string phone, string email, int exceptId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectContactClashes);
        command.AddParameter("$phone", phone);
        command.AddParameter("$email", email);
        command.AddParameter("$exceptId", exceptId);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            reader.Read();
            return (reader.GetInt32("PhoneCount") > 0, reader.GetInt32("EmailCount") > 0);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu nhân viên.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<Employee> GetByDepartment(int departmentId)
    {
        using SqliteCommand command =
            _unitOfWork.CreateCommand(SelectEmployee + " WHERE e.DepartmentId = $departmentId ORDER BY e.Id;");
        command.AddParameter("$departmentId", departmentId);
        try
        {
            var employees = new List<Employee>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                employees.Add(Map(reader));
            }

            return employees;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu nhân viên.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<StaffWorkload> GetWorkloads()
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectWorkloads);
        // The two states whose TicketState.IsActive is true (Q2).
        command.AddParameter("$open", OpenState.StateName);
        command.AddParameter("$inProgress", InProgressState.StateName);
        try
        {
            var workloads = new List<StaffWorkload>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                workloads.Add(new StaffWorkload(
                    reader.GetInt32("Id"),
                    reader.GetInt32("DepartmentId"),
                    reader.GetInt32("IsActive") == 1,
                    reader.GetInt32("ActiveCount")));
            }

            return workloads;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được số phiếu đang giữ của nhân viên.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, string> GetFullNames(IReadOnlyCollection<int> ids)
    {
        var names = new Dictionary<int, string>();
        if (ids.Count == 0)
        {
            return names;
        }

        using SqliteCommand command = _unitOfWork.CreateCommand(SelectFullNames);
        command.AddIdList("$ids", ids);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                names.Add(reader.GetInt32("Id"), reader.GetString("FullName"));
            }

            return names;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được tên nhân viên.", exception);
        }
    }

    /// <inheritdoc />
    public int Add(Employee employee)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertEmployee);
        AddColumns(command, employee);
        // RETURNING Id gives the number SQLite chose in the same statement (no second query).
        return command.ExecuteInt32("Không lưu được nhân viên mới.");
    }

    /// <inheritdoc />
    public void Update(Employee employee)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(UpdateEmployee);
        AddColumns(command, employee);
        command.AddParameter("$id", employee.Id);
        command.ExecuteWrite($"Không lưu được nhân viên {employee.Id}.");
    }

    /// <inheritdoc />
    public bool TryUpdatePassword(Employee employee, string oldHash, string oldSalt)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand("""
            UPDATE employees SET PasswordHash = $hash, Salt = $salt
            WHERE Id = $id AND IsActive = 1 AND PasswordHash = $oldHash AND Salt = $oldSalt;
            """);
        command.AddParameter("$id", employee.Id);
        command.AddParameter("$hash", employee.PasswordHash);
        command.AddParameter("$salt", employee.Salt);
        command.AddParameter("$oldHash", oldHash);
        command.AddParameter("$oldSalt", oldSalt);
        return command.ExecuteWrite("Không lưu được mật khẩu mới.") == 1;
    }

    // Every column but Id, for INSERT and UPDATE alike. Role is the enum name, as the CHECK on Role expects.
    private static void AddColumns(SqliteCommand command, Employee employee)
    {
        command.AddParameter("$username", employee.Username);
        command.AddParameter("$passwordHash", employee.PasswordHash);
        command.AddParameter("$salt", employee.Salt);
        command.AddParameter("$fullName", employee.FullName);
        command.AddParameter("$phone", employee.Phone);
        command.AddParameter("$email", employee.Email);
        command.AddParameter("$role", employee.Role.ToString());
        command.AddParameter("$departmentId", employee.Department.Id);
        command.AddParameter("$isActive", employee.IsActive ? 1 : 0);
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
