using HotelCRM.BLL.Security;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>UC1: log in. Logging out is done by the web page, which deletes the login cookie.</summary>
public sealed class AuthService
{
    private readonly IRepository<Employee> _employees;

    /// <summary>Creates the service.</summary>
    /// <param name="employees">Repository of agents and managers.</param>
    public AuthService(IRepository<Employee> employees)
    {
        _employees = employees;
    }

    /// <summary>
    /// Logs an employee in. Looks the account up by username (case-insensitive), verifies the password
    /// with <see cref="PasswordHasher"/> and lets <see cref="Employee.EnsureLoginValid"/> decide.
    /// </summary>
    /// <returns>The employee who logged in; the caller keeps who is logged in (the login cookie).</returns>
    /// <exception cref="BusinessRuleException">The username does not exist or the password is wrong.</exception>
    public Employee Login(string username, string password)
    {
        string name = (username ?? string.Empty).Trim();
        Employee? account = _employees.GetAll()
            .FirstOrDefault(e => string.Equals(e.Username, name, StringComparison.OrdinalIgnoreCase));
        bool passwordMatches = account is not null
            && PasswordHasher.Verify(password ?? string.Empty, account.PasswordHash, account.Salt);

        return Employee.EnsureLoginValid(account, passwordMatches);
    }
}
