using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// One row of the department list of frm101 (Master), also the figure strip of its detail page. Every count
/// is computed when the page loads (09-giao-dien.md 3.3, "Tổng tính động"); nothing here is stored.
/// </summary>
/// <param name="Department">The department.</param>
/// <param name="HandledTicketTypes">
/// Names of the ticket kinds routed to this department (Q2), from the registered factories; empty for a
/// department that handles none.
/// </param>
/// <param name="EmployeeCount">Employees of the department, locked ones included.</param>
/// <param name="ActiveEmployeeCount">Employees whose account is not locked.</param>
/// <param name="ActiveTicketCount">Open or InProgress tickets held by the department's employees.</param>
public sealed record DepartmentSummary(
    Department Department,
    IReadOnlyList<string> HandledTicketTypes,
    int EmployeeCount,
    int ActiveEmployeeCount,
    int ActiveTicketCount);
