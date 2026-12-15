using HotelCRM.Domain.Common;

namespace HotelCRM.Domain.Staff;

/// <summary>
/// An employee who supervises the agents (Q6). A manager sees the employee list, edits and deletes
/// customers, handles stays, rewards and campaigns, assigns, closes and reopens tickets and reads
/// reports, but does not edit accounts or catalogs and does not start or resolve tickets.
/// </summary>
public sealed class Manager : Employee
{
    /// <summary>Creates a manager.</summary>
    /// <exception cref="ValidationException">See <see cref="Employee"/>.</exception>
    public Manager(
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
    public override EmployeeRole Role => EmployeeRole.Manager;

    /// <inheritdoc />
    public override bool CanManageStaff()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanViewStaff()
    {
        return true;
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
        return true;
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
        return true;
    }

    /// <inheritdoc />
    public override bool CanAssign()
    {
        return true;
    }

    /// <inheritdoc />
    public override bool CanClose()
    {
        return true;
    }

    /// <inheritdoc />
    public override bool CanReopen()
    {
        return true;
    }

    /// <inheritdoc />
    public override bool CanWorkOn(int? assignedAgentId)
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanViewReports()
    {
        return true;
    }

    /// <summary>Rebuilds a manager from stored data.</summary>
    internal static Manager Restore(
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
        return new Manager(id, fullName, phone, email, username, passwordHash, salt, department, isActive);
    }
}
