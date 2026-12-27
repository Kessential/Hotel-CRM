using HotelCRM.BLL.Security;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC01, F1.1.1: log in; F1.1.2: change one's own password. The web page keeps who is logged in (a cookie holding only the employee Id)
/// and logs out by deleting that cookie, so this service has no state of its own.
/// </summary>
public sealed class AuthService
{
    // An unknown username is checked against this hash (of an empty password, with a random salt made once), so it
    // costs the same 100 000 PBKDF2 rounds as a wrong password: the response time does not tell which usernames exist.
    private static readonly string DummySalt = PasswordHasher.GenerateSalt();
    private static readonly string DummyHash = PasswordHasher.Hash(string.Empty, DummySalt);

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
    /// 2. hashes the entered password with the account's salt (PBKDF2) and compares it with the stored hash; with no
    ///    account, against a dummy hash, so that both refusals take as long;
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
        // Verify always runs, before "account is not null" is looked at: no short-circuit skips the hashing.
        bool hashMatches = PasswordHasher.Verify(
            password ?? string.Empty, account?.PasswordHash ?? DummyHash, account?.Salt ?? DummySalt);

        return Employee.EnsureLoginValid(account, account is not null && hashMatches);
    }

    /// <summary>
    /// F1.1.2: the logged-in employee changes their own password (09-giao-dien.md 2.1). Every role may, so there
    /// is no permission to check:
    /// 1. verifies the current password against the stored hash;
    /// 2. hashes the new password with a new salt;
    /// 3. lets <see cref="Employee.ChangePassword"/> decide (current password right, new one long enough);
    /// 4. updates only the credentials if the account is still active and the password has not changed. One UPDATE, which SQLite commits on its own.
    /// </summary>
    /// <param name="actor">The logged-in employee, reloaded from the database for this request.</param>
    /// <exception cref="BusinessRuleException">The current password is wrong or the stored credentials or account status changed.</exception>
    /// <exception cref="ValidationException">The new password is shorter than <see cref="Employee.MinPasswordLength"/>.</exception>
    /// <exception cref="DataAccessException">The database could not be written.</exception>
    public void ChangePassword(Employee actor, string currentPassword, string newPassword)
    {
        bool currentMatches = PasswordHasher.Verify(currentPassword ?? string.Empty, actor.PasswordHash, actor.Salt);
        string salt = PasswordHasher.GenerateSalt();
        string hash = PasswordHasher.Hash(newPassword ?? string.Empty, salt);

        Employee changed = actor.WithChangedPassword(currentMatches, newPassword ?? string.Empty, hash, salt);
        if (!_employees.TryUpdatePassword(changed, actor.PasswordHash, actor.Salt))
        {
            throw new BusinessRuleException("Tài khoản đã thay đổi hoặc bị khóa. Vui lòng đăng nhập lại.");
        }
    }
}
