using HotelCRM.Domain.Common;

namespace HotelCRM.Domain.Staff;

/// <summary>
/// A front desk employee (Q6). A receptionist adds and edits customer profiles, books, checks guests
/// in and out and redeems rewards. Like every role, a receptionist may also open tickets and record
/// surveys, which need no permission. A receptionist does not delete customers, create campaigns,
/// handle tickets, see the employee list or read reports.
/// </summary>
public sealed class Receptionist : Employee
{
    /// <summary>Creates a receptionist.</summary>
    /// <exception cref="ValidationException">See <see cref="Employee"/>.</exception>
    public Receptionist(
        int id,
        string fullName,
        string phone,
        string email,
        string username,
        string passwordHash,
        string salt,
        Department department,
        bool isActive = true)
        : base(id, fullName, phone, email, username, passwordHash, salt, department, isActive)
    {
    }

    /// <inheritdoc />
    public override EmployeeRole Role => EmployeeRole.Receptionist;

    /// <inheritdoc />
    public override bool CanManageStaff()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanViewStaff()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanManageCatalogs()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanEditCustomers()
    {
        return true;
    }

    /// <inheritdoc />
    public override bool CanDeleteCustomers()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanManageStays()
    {
        return true;
    }

    /// <inheritdoc />
    public override bool CanRedeemRewards()
    {
        return true;
    }

    /// <inheritdoc />
    public override bool CanCreateCampaigns()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanAssign()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanClose()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanReopen()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanWorkOn(int? assignedAgentId)
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanViewReports()
    {
        return false;
    }

    /// <summary>Rebuilds a receptionist from stored data.</summary>
    internal static Receptionist Restore(
        int id,
        string fullName,
        string phone,
        string email,
        string username,
        string passwordHash,
        string salt,
        Department department,
        bool isActive)
    {
        return new Receptionist(id, fullName, phone, email, username, passwordHash, salt, department, isActive);
    }
}
