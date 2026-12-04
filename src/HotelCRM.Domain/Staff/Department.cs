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
