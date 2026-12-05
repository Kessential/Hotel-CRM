using HotelCRM.Domain.Customers;

namespace HotelCRM.BLL.Services;

/// <summary>
/// One line of the "Tương tác" tab of frm201: the interaction and the name of the employee who recorded it,
/// null when the system recorded it.
/// </summary>
public sealed record CustomerInteractionRow(Interaction Interaction, string? EmployeeName);
