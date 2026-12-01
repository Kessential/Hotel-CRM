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
