using HotelCRM.Domain.Common;

namespace HotelCRM.Domain.Staff;

/// <summary>
/// System administrator. Has every permission of the matrix (Q6), including starting and resolving a
/// ticket assigned to somebody else, so a supervisor can step in when an agent is away. The
/// administrator still follows every business rule (Q1, Q2, Q10, Q13): permissions only.
/// </summary>
public sealed class Administrator : Employee
{
    /// <summary>Creates an administrator.</summary>
    /// <exception cref="ValidationException">See <see cref="Employee"/>.</exception>
    public Administrator(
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
    public override EmployeeRole Role => EmployeeRole.Administrator;

    /// <inheritdoc />
    public override bool CanManageStaff()
    {
        return true;
    }

    /// <inheritdoc />
    public override bool CanViewStaff()
    {
        return true;
    }

    /// <inheritdoc />
    public override bool CanManageCatalogs()
    {
        return true;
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
        return true;
    }

    /// <inheritdoc />
    public override bool CanViewReports()
    {
        return true;
    }

    /// <summary>Rebuilds an administrator from stored data.</summary>
    internal static Administrator Restore(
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
        return new Administrator(id, fullName, phone, email, username, passwordHash, salt, department, isActive);
    }
}
