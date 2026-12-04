using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>One row of the employee tab of frm101 (Detail).</summary>
/// <param name="Employee">The employee.</param>
/// <param name="ActiveTicketCount">Open or InProgress tickets assigned to the employee.</param>
/// <param name="HoldsTickets">
/// True for a customer care agent, the only role tickets are assigned to (Q2): the page shows
/// "<paramref name="ActiveTicketCount"/> / maximum" for them and "—" for the other roles.
/// </param>
public sealed record StaffRow(Employee Employee, int ActiveTicketCount, bool HoldsTickets);
