namespace HotelCRM.Domain.Staff;

/// <summary>
/// Reads employee accounts from storage. Implemented by the DAL (EmployeeRepository) on the
/// <c>employees</c> table; the services only know this interface, so unit tests can use a fake.
/// Read only for now: no page writes employees until frm101 (P3).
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
