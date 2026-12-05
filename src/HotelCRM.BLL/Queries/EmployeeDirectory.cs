using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Queries;

/// <summary>
/// Gives the customer subsystem the employee names of its grids (column "Nhân viên" of frm201, "Người ghi" of
/// frm206), because it may not read the <c>employees</c> table. Built on the employee repository only, not on
/// <c>EmployeeService</c>: reading names needs no permission (every role sees these pages) and no transaction,
/// so a call joins the caller's.
/// </summary>
public sealed class EmployeeDirectory : IEmployeeDirectory
{
    private readonly IEmployeeRepository _employees;

    /// <summary>Creates the directory on the request's employee repository.</summary>
    public EmployeeDirectory(IEmployeeRepository employees)
    {
        _employees = employees;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, string> GetNames(IReadOnlyCollection<int> employeeIds)
    {
        // One query for the whole list; the repository returns an empty result for an empty list without querying.
        return _employees.GetFullNames(employeeIds);
    }
}
