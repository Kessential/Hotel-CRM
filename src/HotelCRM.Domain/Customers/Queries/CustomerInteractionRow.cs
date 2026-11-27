namespace HotelCRM.Domain.Customers.Queries;

/// <summary>One interaction on the "Tương tác" tab of frm201, with the name of the employee who recorded it.</summary>
/// <param name="EmployeeName">Null when the system recorded it (channel System).</param>
public sealed record CustomerInteractionRow(
    DateTime OccurredAt,
    ContactChannel Channel,
    string Summary,
    string? EmployeeName);
