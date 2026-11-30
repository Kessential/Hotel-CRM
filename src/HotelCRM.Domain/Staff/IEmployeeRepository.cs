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
}
