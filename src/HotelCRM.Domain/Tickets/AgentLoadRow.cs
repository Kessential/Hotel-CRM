namespace HotelCRM.Domain.Tickets;

/// <summary>
/// One active customer care agent as the "Giao cho" box lists them: name, department and how many Open or
/// InProgress tickets they hold (Q2).
/// </summary>
/// <param name="AgentId">Employee Id of the agent.</param>
/// <param name="FullName">Name of the agent.</param>
/// <param name="DepartmentName">Name of the agent's department.</param>
/// <param name="ActiveCount">Open or InProgress tickets assigned to the agent.</param>
public sealed record AgentLoadRow(int AgentId, string FullName, string DepartmentName, int ActiveCount);
