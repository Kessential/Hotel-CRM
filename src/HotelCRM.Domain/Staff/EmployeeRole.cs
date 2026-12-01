namespace HotelCRM.Domain.Staff;

/// <summary>
/// Role of an employee: the value of the column <c>employees.Role</c>, which the DAL reads to build
/// the matching subclass of <see cref="Employee"/>. Permissions come from the subclass, not from this value.
/// </summary>
public enum EmployeeRole
{
    /// <summary>Manages accounts and catalogs; has every permission (<see cref="Staff.Administrator"/>).</summary>
    Administrator,

    /// <summary>Assigns, closes and reopens tickets and reads reports (<see cref="Staff.Manager"/>).</summary>
    Manager,

    /// <summary>Front desk: customers, stays and rewards. The class is written by TV2.</summary>
    Receptionist,

    /// <summary>Customer care agent: handles the tickets assigned to them (<see cref="Staff.Agent"/>).</summary>
    Agent,
}
