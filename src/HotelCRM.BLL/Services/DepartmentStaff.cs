namespace HotelCRM.BLL.Services;

/// <summary>The detail page of one department on frm101: figures, employees and the tickets they hold.</summary>
/// <param name="Summary">The department and its figures, as in the list.</param>
/// <param name="Employees">Employees of the department, locked ones included, ordered by Id.</param>
/// <param name="Tickets">Open or InProgress tickets held by those employees, earliest deadline first.</param>
/// <param name="MaxActiveTickets">Q2 limit per agent (<c>BusinessSettings.MaxActiveTickets</c>), for "3 / 5".</param>
public sealed record DepartmentStaff(
    DepartmentSummary Summary,
    IReadOnlyList<StaffRow> Employees,
    IReadOnlyList<HeldTicketRow> Tickets,
    int MaxActiveTickets);
