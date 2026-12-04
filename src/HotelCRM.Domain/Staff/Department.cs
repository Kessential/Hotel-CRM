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

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Cần nhập tên phòng ban.");
        }

        Id = id;
        Code = code.Trim();
        Name = name.Trim();
    }

    /// <summary>Identifier assigned by the repository.</summary>
    public int Id { get; }

    /// <summary>
    /// Short code used to route tickets: <c>GUEST</c> (Guest Relations), <c>HOUSE</c> (Housekeeping),
    /// <c>ENG</c> (Engineering), <c>FRONT</c> (Front Office).
    /// </summary>
    public string Code { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>
    /// Q2, automatic assignment: of this department's agents, the one who holds the fewest Open or InProgress
    /// tickets among those who can still take one; on a tie, the smaller Id, so the same data always gives the
    /// same agent. The agent who holds the ticket now is not a candidate, so automatic assignment always moves
    /// the ticket to somebody else.
    /// </summary>
    /// <param name="agents">Active agents of this department, looked up by the service.</param>
    /// <param name="activeCounts">Agent Id → tickets the agent holds now; has every agent of <paramref name="agents"/>.</param>
    /// <param name="maxActive"><see cref="BusinessSettings.MaxActiveTickets"/>.</param>
    /// <param name="holderId">Agent who holds the ticket now; null when nobody does.</param>
    /// <exception cref="BusinessRuleException">No other agent of the department can take another ticket (or it has none).</exception>
    public Agent PickAssignee(
        IReadOnlyList<Agent> agents, IReadOnlyDictionary<int, int> activeCounts, int maxActive,
        int? holderId = null)
    {
        Agent? chosen = agents
            .Where(agent => agent.Id != holderId && agent.CanTake(activeCounts[agent.Id], maxActive))
            .OrderBy(agent => activeCounts[agent.Id])
            .ThenBy(agent => agent.Id)
            .FirstOrDefault();

        string other = holderId is null ? "" : " khác";
        return chosen ?? throw new BusinessRuleException(
            $"Bộ phận {Name} không còn nhân viên nào{other} nhận thêm được phiếu yêu cầu.");
    }

    /// <summary>Returns the display name, so the department can be shown directly in lists.</summary>
    public override string ToString()
    {
        return Name;
    }

    /// <summary>Rebuilds a department from stored data.</summary>
    internal static Department Restore(int id, string code, string name)
    {
        return new Department(id, code, name);
    }
}
