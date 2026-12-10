namespace HotelCRM.BLL.Services;

/// <summary>
/// What "Tự động" of the assignment modal on frm104 would do now (Q2): the handling department of the ticket's
/// kind and the agent it would pick. Nothing is stored; <see cref="TicketService.AutoAssign"/> picks again when
/// the user confirms, so a change in between is still checked.
/// </summary>
/// <param name="DepartmentName">Department that handles the ticket's kind.</param>
/// <param name="AgentName">Agent who would get the ticket, or null when nobody in the department can take it.</param>
public sealed record AutoAssignPreview(string DepartmentName, string? AgentName);
