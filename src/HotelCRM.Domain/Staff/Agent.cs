using HotelCRM.Domain.Common;

namespace HotelCRM.Domain.Staff;

/// <summary>
/// A customer care agent. An agent may start and resolve only the tickets assigned to them and has
/// none of the other permissions (Q6); an agent holds at most <see cref="BusinessSettings.MaxActiveTickets"/>
/// active tickets (Q2).
/// </summary>
public sealed class Agent : Employee
{
    /// <summary>Creates an agent.</summary>
    /// <exception cref="ValidationException">See <see cref="Employee"/>.</exception>
    public Agent(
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
    public override EmployeeRole Role => EmployeeRole.Agent;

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
        return false;
    }

    /// <inheritdoc />
    public override bool CanDeleteCustomers()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanManageStays()
    {
        return false;
    }

    /// <inheritdoc />
    public override bool CanRedeemRewards()
    {
        return false;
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

    /// <summary>True only for a ticket assigned to this agent.</summary>
    /// <param name="assignedAgentId">Id of the agent the ticket is assigned to; null when it is unassigned.</param>
    public override bool CanWorkOn(int? assignedAgentId)
    {
        return assignedAgentId == Id;
    }

    /// <inheritdoc />
    public override bool CanViewReports()
    {
        return false;
    }

    /// <summary>
    /// Q2: whether this agent can take one more ticket, i.e. <paramref name="activeCount"/> is
    /// below <paramref name="maxActive"/>. Used to build the candidate list for automatic assignment.
    /// </summary>
    /// <param name="activeCount">Tickets assigned to this agent that are Open or InProgress.</param>
    /// <param name="maxActive"><see cref="BusinessSettings.MaxActiveTickets"/>.</param>
    public bool CanTake(int activeCount, int maxActive)
    {
        return activeCount < maxActive;
    }

    /// <summary>Q2: stops an assignment that would exceed the limit of active tickets.</summary>
    /// <param name="activeCount">Tickets assigned to this agent that are Open or InProgress.</param>
    /// <param name="maxActive"><see cref="BusinessSettings.MaxActiveTickets"/>.</param>
    /// <exception cref="BusinessRuleException">
    /// <paramref name="activeCount"/> is greater than or equal to <paramref name="maxActive"/>.
    /// </exception>
    public void EnsureCanTake(int activeCount, int maxActive)
    {
        if (!CanTake(activeCount, maxActive))
        {
            throw new BusinessRuleException(
                $"Nhân viên {FullName} đang giữ {activeCount} phiếu yêu cầu chưa xong; mỗi nhân viên giữ tối đa {maxActive} phiếu.");
        }
    }

    /// <summary>Rebuilds an agent from stored data.</summary>
    internal static Agent Restore(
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
        return new Agent(id, fullName, phone, email, username, passwordHash, salt, department, isActive);
    }
}
