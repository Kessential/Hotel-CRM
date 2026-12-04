namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// Boundary interface: the employee names the customer pages (TV2) show, because TV2 may not read the
/// <c>employees</c> table of TV1. Declared by TV2, implemented by TV1 (<c>EmployeeDirectory</c>).
/// Signature agreed 29/11 (07-thiet-ke-lop.md, section 6.3).
/// </summary>
public interface IEmployeeDirectory
{
    /// <summary>
    /// Full names by employee id for the whole list, in one query, so a grid makes no N+1 calls. Unknown ids are
    /// left out; an empty list gives an empty result without a query.
    /// </summary>
    /// <param name="employeeIds">Ids of the employees to name; repeats are allowed.</param>
    IReadOnlyDictionary<int, string> GetNames(IReadOnlyCollection<int> employeeIds);
}
