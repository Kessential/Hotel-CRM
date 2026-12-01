using HotelCRM.Domain.Common;

namespace HotelCRM.Domain.Staff;

/// <summary>
/// An employee who can log in: account, department and whether the account is active.
/// Declares the 13 permissions of the matrix in <c>04-quy-tac.md</c> section 1.2 (rule Q6) as abstract
/// <c>Can…()</c> questions that every role subclass answers, and checks them once here in the
/// non-virtual <c>EnsureCan…()</c> methods that the services call. No code asks for the role to decide a permission.
/// </summary>
public abstract class Employee : Person
{
    /// <summary>Creates an employee account.</summary>
    /// <param name="isActive">False for a locked account; a new employee is always active.</param>
    /// <exception cref="ValidationException">
    /// Name, phone or email is invalid (see <see cref="Person"/>), or username, password hash, salt or department is missing.
    /// </exception>
    protected Employee(
        int id,
        string fullName,
        string phone,
        string email,
        string username,
        string passwordHash,
        string salt,
        Department department,
        bool isActive = true)
        : base(id, fullName, phone, email)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ValidationException("Cần nhập tên đăng nhập.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash) || string.IsNullOrWhiteSpace(salt))
        {
            throw new ValidationException("Thiếu mật khẩu đã băm hoặc muối của tài khoản.");
        }

        Username = username.Trim();
        PasswordHash = passwordHash;
        Salt = salt;
        Department = department ?? throw new ValidationException("Cần chọn phòng ban.");
        IsActive = isActive;
    }

    /// <summary>Login name; compared case-insensitively.</summary>
    public string Username { get; }

    /// <summary>PBKDF2-SHA256 hash of the password, Base64 encoded. The password itself is never stored.</summary>
    public string PasswordHash { get; }

    /// <summary>Random 16-byte salt of this account, Base64 encoded.</summary>
    public string Salt { get; }

    /// <summary>Department the employee works in.</summary>
    public Department Department { get; }

    /// <summary>False when the account is locked: the employee can no longer log in (<see cref="EnsureLoginValid"/>).</summary>
    public bool IsActive { get; }

    /// <summary>Role stored in <c>employees.Role</c>; fixed by the concrete class.</summary>
    public abstract EmployeeRole Role { get; }

    /// <summary>Whether this employee may add and edit accounts, departments and employees.</summary>
    public abstract bool CanManageStaff();

    /// <summary>Whether this employee may see the employee list.</summary>
    public abstract bool CanViewStaff();

    /// <summary>Whether this employee may edit the room and reward catalogs.</summary>
    public abstract bool CanManageCatalogs();

    /// <summary>Whether this employee may add and edit customer profiles.</summary>
    public abstract bool CanEditCustomers();

    /// <summary>Whether this employee may delete customers.</summary>
    public abstract bool CanDeleteCustomers();

    /// <summary>Whether this employee may book, check in and check out.</summary>
    public abstract bool CanManageStays();

    /// <summary>Whether this employee may redeem rewards for a customer.</summary>
    public abstract bool CanRedeemRewards();

    /// <summary>Whether this employee may create customer care campaigns.</summary>
    public abstract bool CanCreateCampaigns();

    /// <summary>Whether this employee may assign or reassign tickets.</summary>
    public abstract bool CanAssign();

    /// <summary>Whether this employee may close tickets.</summary>
    public abstract bool CanClose();

    /// <summary>Whether this employee may reopen tickets.</summary>
    public abstract bool CanReopen();

    /// <summary>Whether this employee may start and resolve a ticket assigned to the given agent.</summary>
    /// <param name="assignedAgentId">Id of the agent the ticket is assigned to; null when it is unassigned.</param>
    public abstract bool CanWorkOn(int? assignedAgentId);

    /// <summary>Whether this employee may read the reports and the dashboard and export them.</summary>
    public abstract bool CanViewReports();

    /// <summary>Q6: stops the operation unless <see cref="CanManageStaff"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanManageStaff"/> returns false.</exception>
    public void EnsureCanManageStaff()
    {
        Require(CanManageStaff(), "Bạn không có quyền thêm, sửa tài khoản, phòng ban, nhân viên.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanViewStaff"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanViewStaff"/> returns false.</exception>
    public void EnsureCanViewStaff()
    {
        Require(CanViewStaff(), "Bạn không có quyền xem danh sách nhân viên.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanManageCatalogs"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanManageCatalogs"/> returns false.</exception>
    public void EnsureCanManageCatalogs()
    {
        Require(CanManageCatalogs(), "Bạn không có quyền sửa danh mục phòng, quà tặng.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanEditCustomers"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanEditCustomers"/> returns false.</exception>
    public void EnsureCanEditCustomers()
    {
        Require(CanEditCustomers(), "Bạn không có quyền thêm, sửa hồ sơ khách.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanDeleteCustomers"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanDeleteCustomers"/> returns false.</exception>
    public void EnsureCanDeleteCustomers()
    {
        Require(CanDeleteCustomers(), "Bạn không có quyền xóa khách.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanManageStays"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanManageStays"/> returns false.</exception>
    public void EnsureCanManageStays()
    {
        Require(CanManageStays(), "Bạn không có quyền thao tác đặt phòng, nhận phòng, trả phòng.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanRedeemRewards"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanRedeemRewards"/> returns false.</exception>
    public void EnsureCanRedeemRewards()
    {
        Require(CanRedeemRewards(), "Bạn không có quyền đổi quà.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanCreateCampaigns"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanCreateCampaigns"/> returns false.</exception>
    public void EnsureCanCreateCampaigns()
    {
        Require(CanCreateCampaigns(), "Bạn không có quyền tạo chương trình chăm sóc.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanAssign"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanAssign"/> returns false.</exception>
    public void EnsureCanAssign()
    {
        Require(CanAssign(), "Bạn không có quyền phân công phiếu yêu cầu.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanClose"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanClose"/> returns false.</exception>
    public void EnsureCanClose()
    {
        Require(CanClose(), "Bạn không có quyền đóng phiếu yêu cầu.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanReopen"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanReopen"/> returns false.</exception>
    public void EnsureCanReopen()
    {
        Require(CanReopen(), "Bạn không có quyền mở lại phiếu yêu cầu.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanWorkOn"/> is true for the ticket's agent.</summary>
    /// <param name="assignedAgentId">Id of the agent the ticket is assigned to; null when it is unassigned.</param>
    /// <exception cref="AuthorizationException"><see cref="CanWorkOn"/> returns false.</exception>
    public void EnsureCanWorkOn(int? assignedAgentId)
    {
        Require(CanWorkOn(assignedAgentId), "Chỉ nhân viên được giao mới bắt đầu, giải quyết được phiếu yêu cầu này.");
    }

    /// <summary>Q6: stops the operation unless <see cref="CanViewReports"/> is true.</summary>
    /// <exception cref="AuthorizationException"><see cref="CanViewReports"/> returns false.</exception>
    public void EnsureCanViewReports()
    {
        Require(CanViewReports(), "Bạn không có quyền xem báo cáo.");
    }

    /// <summary>
    /// Decides the outcome of a login attempt. The service looks the account up and verifies the
    /// password; this method turns the two results into either the logged-in employee or an error.
    /// A wrong username and a wrong password give the same message, so nobody can find out which
    /// usernames exist. The lock is checked only after the password matched, so somebody who does
    /// not know the password cannot find out which accounts are locked either.
    /// </summary>
    /// <param name="account">Account found for the entered username, or null when there is none.</param>
    /// <param name="passwordMatches">Whether the entered password matches the stored hash.</param>
    /// <returns>The employee who is now logged in.</returns>
    /// <exception cref="BusinessRuleException">
    /// The account does not exist, the password is wrong, or the account is locked.
    /// </exception>
    public static Employee EnsureLoginValid(Employee? account, bool passwordMatches)
    {
        if (account is null || !passwordMatches)
        {
            throw new BusinessRuleException("Tên đăng nhập hoặc mật khẩu không đúng.");
        }

        if (!account.IsActive)
        {
            throw new BusinessRuleException("Tài khoản đã bị khóa. Liên hệ quản trị hệ thống.");
        }

        return account;
    }

    private static void Require(bool allowed, string message)
    {
        if (!allowed)
        {
            throw new AuthorizationException(message);
        }
    }
}
