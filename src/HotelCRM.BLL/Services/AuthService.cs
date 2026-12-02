using HotelCRM.BLL.Security;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC01, F1.1.1: log in. The web page keeps who is logged in (a cookie holding only the employee Id)
/// and logs out by deleting that cookie, so this service has no state of its own.
/// </summary>
public sealed class AuthService
{
    private readonly IEmployeeRepository _employees;

    /// <summary>Creates the service on the request's employee repository.</summary>
    /// <param name="employees">Reads employee accounts from the <c>employees</c> table.</param>
    public AuthService(IEmployeeRepository employees)
    {
        _employees = employees;
    }

    /// <summary>
    /// Logs an employee in (09-giao-dien.md 2.1):
    /// 1. looks the account up by username, ignoring case and surrounding spaces;
    /// 2. hashes the entered password with the account's salt (PBKDF2) and compares it with the stored hash;
    /// 3. lets <see cref="Employee.EnsureLoginValid"/> decide: the employee, or the error to show.
    /// </summary>
    /// <returns>The employee who logged in.</returns>
    /// <exception cref="BusinessRuleException">
    /// The username does not exist or the password is wrong (one message for both), or the account is locked.
    /// </exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public Employee Login(string username, string password)
    {
        Employee? account = _employees.FindByUsername((username ?? string.Empty).Trim());
        bool passwordMatches = account is not null
            && PasswordHasher.Verify(password ?? string.Empty, account.PasswordHash, account.Salt);

        return Employee.EnsureLoginValid(account, passwordMatches);
    }
}
