using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>What the add/edit employee form of frm101 sends to <see cref="EmployeeService.SaveEmployee"/>.</summary>
/// <param name="Id">Null for a new employee; the Id of the employee to edit otherwise.</param>
/// <param name="FullName">Full name.</param>
/// <param name="Username">Login name, unique ignoring case.</param>
/// <param name="Phone">10 digits starting with 0.</param>
/// <param name="Email">Email address.</param>
/// <param name="Role">Role chosen; decides the subclass of <see cref="Employee"/>.</param>
/// <param name="DepartmentId">Department the employee works in.</param>
/// <param name="Password">Required for a new employee; empty when editing keeps the current password.</param>
public sealed record EmployeeDraft(
    int? Id,
    string FullName,
    string Username,
    string Phone,
    string Email,
    EmployeeRole Role,
    int DepartmentId,
    string? Password);
