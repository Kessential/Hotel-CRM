namespace HotelCRM.Domain.Tickets;

/// <summary>
/// One line of R1, performance of a customer care agent (<c>09-giao-dien.md</c> 3.8), over the tickets created in
/// the report range and assigned to the agent now.
/// </summary>
/// <param name="AgentId">Employee Id of the agent.</param>
/// <param name="FullName">Name of the agent.</param>
/// <param name="DepartmentName">Name of the agent's department.</param>
/// <param name="AssignedCount">Tickets assigned to the agent, in every state.</param>
/// <param name="ResolvedCount">Those that are Resolved or Closed.</param>
/// <param name="AverageHours">
/// Mean of (latest resolution − creation) in hours over <paramref name="ResolvedCount"/>; null when none is resolved.
/// </param>
/// <param name="LateCount">Those that are late by Q3 (as the overdue filter of frm103).</param>
public sealed record AgentPerformanceRow(
    int AgentId,
    string FullName,
    string DepartmentName,
    int AssignedCount,
    int ResolvedCount,
    decimal? AverageHours,
    int LateCount);
