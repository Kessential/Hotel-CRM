namespace HotelCRM.Domain.Staff;

/// <summary>
/// Reads and writes employee accounts (<c>employees</c>). Implemented by the DAL (EmployeeRepository); the
/// services only know this interface, so unit tests can use a fake.
/// </summary>
public interface IEmployeeRepository
{
    /// <summary>Returns the employee with the given Id as the subclass of its role, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Employee? FindById(int id);

    /// <summary>
    /// Returns the employee whose username matches, ignoring case, as the subclass of its role,
    /// or null when there is none. Locked accounts are returned too: the login decides what to do with them.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Employee? FindByUsername(string username);

    /// <summary>Returns the employees of a department, locked ones included, ordered by Id.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Employee> GetByDepartment(int departmentId);

    /// <summary>
    /// Whether another employee, locked ones included, already has this phone number or this email (case ignored).
    /// </summary>
    /// <param name="phone">Phone number to look for.</param>
    /// <param name="email">Email to look for.</param>
    /// <param name="exceptId">Employee being saved, who does not clash with themselves; 0 for a new one.</param>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    (bool PhoneTaken, bool EmailTaken) FindContactClashes(string phone, string email, int exceptId);

    /// <summary>
    /// Every employee with the number of tickets they hold (Open or InProgress, Q2), 0 included, locked
    /// employees included (their tickets stay assigned to them). One query, counted per
    /// <c>tickets.AssignedAgentId</c>; frm101 adds the rows up per department.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<StaffWorkload> GetWorkloads();

    /// <summary>
    /// Full names by Id for a whole list, in one query (<c>IEmployeeDirectory</c>, frm201, frm206). Locked
    /// employees are named too, because old rows still point to them; unknown Ids are left out; an empty list
    /// gives an empty result without a query.
    /// </summary>
    /// <param name="ids">Ids to name; repeats are allowed.</param>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyDictionary<int, string> GetFullNames(IReadOnlyCollection<int> ids);

    /// <summary>Saves a new employee and returns the Id given by SQLite; <paramref name="employee"/> keeps Id 0.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database refused the row or could not be written.</exception>
    int Add(Employee employee);

    /// <summary>
    /// Saves every column of an existing employee: account, contact, role (the subclass), department, lock
    /// and password hash.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database refused the row or could not be written.</exception>
    void Update(Employee employee);

    /// <summary>Writes credentials only if the account is still active and credentials are unchanged.</summary>
    bool TryUpdatePassword(Employee employee, string oldHash, string oldSalt);

    /// <summary>
    /// Q2: returns the agent with the given Id who may receive tickets (role Agent, not locked), or null when
    /// there is none. Typed <see cref="Agent"/> because only an agent can hold a ticket
    /// (<see cref="Tickets.SupportTicket.AssignTo"/>).
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Agent? FindActiveAgentById(int id);

    /// <summary>Q2: the candidates of automatic assignment: every active agent of a department, in one query.</summary>
    /// <param name="departmentCode">Code of the department, e.g. GUEST.</param>
    /// <returns>Empty when the department has no active agent.</returns>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Agent> FindActiveAgents(string departmentCode);
}
