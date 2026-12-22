using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Staff;

/// <summary>
/// A hotel department. It does not hold its employees: the employees of a department are read from
/// the database when a page needs them.
/// </summary>
public sealed class Department : IEntity
{
    /// <summary>Creates a department.</summary>
    /// <exception cref="ValidationException">Code or name is empty.</exception>
    public Department(int id, string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ValidationException("Cần nhập mã phòng ban.");
        }

        Id = id;
        // Upper case, like GUEST, HOUSE, ENG: tickets are routed by an exact match on the code, so "guest" must
        // not become a second department next to GUEST.
        Code = code.Trim().ToUpperInvariant();
        Name = ValidateName(name);
    }

    /// <summary>Identifier assigned by the repository.</summary>
    public int Id { get; }

    /// <summary>
    /// Short code used to route tickets: <c>GUEST</c> (Guest Relations), <c>HOUSE</c> (Housekeeping),
    /// <c>ENG</c> (Engineering), <c>FRONT</c> (Front Office).
    /// </summary>
    public string Code { get; }

    /// <summary>Display name.</summary>
    public string Name { get; private set; }

    /// <summary>
    /// F1.2: gives the department a new name. The code cannot change: tickets are routed to a department by
    /// its code (<c>HandlingDepartmentCode</c>, Q2), so a new code would stop automatic assignment.
    /// </summary>
    /// <exception cref="ValidationException">The name is empty.</exception>
    public void Rename(string name)
    {
        Name = ValidateName(name);
    }

    /// <summary>
    /// F1.2: no two departments share a code or a name (UNIQUE columns of <c>departments</c>). The service looked
    /// up the departments that already have this code and this name; finding this same department is not a clash.
    /// </summary>
    /// <param name="sameCode">Department found with the same code, or null.</param>
    /// <param name="sameName">Department found with the same name, or null.</param>
    /// <exception cref="BusinessRuleException">Another department already has the code or the name.</exception>
    public void EnsureUnique(Department? sameCode, Department? sameName)
    {
        if (sameCode is not null && sameCode.Id != Id)
        {
            throw new BusinessRuleException($"Mã phòng ban {Code} đã được dùng.");
        }

        if (sameName is not null && sameName.Id != Id)
        {
            throw new BusinessRuleException($"Tên phòng ban {Name} đã được dùng.");
        }
    }

    /// <summary>
    /// Q2, automatic assignment: of this department's agents, the one who holds the fewest Open or InProgress
    /// tickets among those who can still take one; on a tie, the smaller Id, so the same data always gives the
    /// same agent. The agent who holds the ticket now is not a candidate, so automatic assignment always moves
    /// the ticket to somebody else.
    /// </summary>
    /// <param name="agents">Active agents of this department, looked up by the service.</param>
    /// <param name="activeCounts">Agent Id → tickets the agent holds now. An agent without a count is not a candidate.</param>
    /// <param name="maxActive"><see cref="BusinessSettings.MaxActiveTickets"/>.</param>
    /// <param name="holderId">Agent who holds the ticket now; null when nobody does.</param>
    /// <exception cref="BusinessRuleException">No other agent of the department can take another ticket (or it has none).</exception>
    public Agent PickAssignee(
        IReadOnlyList<Agent> agents, IReadOnlyDictionary<int, int> activeCounts, int maxActive,
        int? holderId = null)
    {
        Agent? chosen = FindAssignee(agents, activeCounts, maxActive, holderId);
        string other = holderId is null ? "" : " khác";
        return chosen ?? throw new BusinessRuleException(
            $"Bộ phận {Name} không còn nhân viên nào{other} nhận thêm được phiếu yêu cầu.");
    }

    /// <summary>
    /// The agent <see cref="PickAssignee"/> would choose, or null when nobody can take the ticket. frm104 shows
    /// it next to "Tự động" before anything is saved, so the page does not have to provoke the refusal.
    /// The agents and the counts come from two queries: an agent who joined the department between them has no
    /// count yet and is skipped, because nobody can say whether they are full.
    /// </summary>
    public Agent? FindAssignee(
        IReadOnlyList<Agent> agents, IReadOnlyDictionary<int, int> activeCounts, int maxActive,
        int? holderId = null)
    {
        return agents
            .Where(agent => agent.Id != holderId
                && activeCounts.TryGetValue(agent.Id, out int count) && agent.CanTake(count, maxActive))
            .OrderBy(agent => activeCounts[agent.Id])
            .ThenBy(agent => agent.Id)
            .FirstOrDefault();
    }

    /// <summary>Returns the display name, so the department can be shown directly in lists.</summary>
    public override string ToString()
    {
        return Name;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Cần nhập tên phòng ban.");
        }

        return name.Trim();
    }

    /// <summary>Rebuilds a department from stored data.</summary>
    internal static Department Restore(int id, string code, string name)
    {
        return new Department(id, code, name);
    }
}
