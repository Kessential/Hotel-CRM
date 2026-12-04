namespace HotelCRM.Domain.Staff;

/// <summary>
/// One employee with the number of tickets they hold now (<see cref="IEmployeeRepository.GetWorkloads"/>):
/// the figures of frm101, computed when the page loads and never stored.
/// </summary>
/// <param name="EmployeeId">The employee.</param>
/// <param name="DepartmentId">Department the employee works in.</param>
/// <param name="IsActive">False for a locked account.</param>
/// <param name="ActiveTicketCount">Open or InProgress tickets assigned to the employee.</param>
public sealed record StaffWorkload(int EmployeeId, int DepartmentId, bool IsActive, int ActiveTicketCount);
