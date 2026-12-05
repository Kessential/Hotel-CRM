using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Report queries R1 and R2 of the customer care subsystem (frm106), each in one statement. The range is on the
/// creation time: <c>CreatedAt &gt;= $from AND CreatedAt &lt; $toNext</c>, where <c>$toNext</c> is the day after the
/// last day, so the last day is included whole and the index-friendly column comparison stays plain text order
/// (times are stored as <c>yyyy-MM-dd HH:mm:ss</c>).
/// </summary>
public sealed class CustomerCareReportQuery : ICustomerCareReportQuery
{
    // R1. The tickets of the range are joined in the ON clause, so an agent without tickets keeps one row with
    // zero counts (COUNT(t.Id) skips the NULL row of the LEFT JOIN). Q3 lateness as in TicketRepository.IsOverdue:
    // a ticket being handled is late once now is after the deadline, a finished one when its latest resolution
    // came after it; a reopened ticket is being handled, so its old ResolvedAt does not count.
    private const string SelectAgentPerformance = """
        SELECT e.Id, e.FullName, d.Name AS DepartmentName,
               COUNT(t.Id) AS AssignedCount,
               COALESCE(SUM(t.State IN ($resolved, $closed)), 0) AS ResolvedCount,
               AVG(CASE WHEN t.State IN ($resolved, $closed)
                        THEN (julianday(t.ResolvedAt) - julianday(t.CreatedAt)) * 24 END) AS AverageHours,
               COALESCE(SUM((t.State IN ($open, $inProgress) AND t.DueAt < $now)
                         OR (t.State IN ($resolved, $closed) AND t.ResolvedAt > t.DueAt)), 0) AS LateCount
        FROM employees e
        JOIN departments d ON d.Id = e.DepartmentId
        LEFT JOIN tickets t ON t.AssignedAgentId = e.Id AND t.CreatedAt >= $from AND t.CreatedAt < $toNext
        WHERE e.Role = $agentRole
        GROUP BY e.Id, e.FullName, d.Name, e.IsActive
        HAVING e.IsActive = 1 OR COUNT(t.Id) > 0
        ORDER BY d.Name, e.FullName, e.Id;
        """;

    // R2. Each ticket falls in exactly one of the four groups (10-kiem-thu.md 4.1): the two finished states compare
    // the latest resolution with the deadline ("equal" is on time), the two working states compare now with it.
    private const string SelectSlaCounts = """
        SELECT Type,
               CAST(strftime('%Y', CreatedAt) AS INTEGER) AS Year,
               CAST(strftime('%m', CreatedAt) AS INTEGER) AS Month,
               CustomerId,
               SUM(State IN ($resolved, $closed) AND ResolvedAt <= DueAt) AS ResolvedOnTime,
               SUM(State IN ($resolved, $closed) AND ResolvedAt > DueAt) AS ResolvedLate,
               SUM(State IN ($open, $inProgress) AND DueAt >= $now) AS OpenOnTime,
               SUM(State IN ($open, $inProgress) AND DueAt < $now) AS OpenOverdue
        FROM tickets
        WHERE CreatedAt >= $from AND CreatedAt < $toNext
        GROUP BY Type, Year, Month, CustomerId;
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the query on the request's unit of work.</summary>
    public CustomerCareReportQuery(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public IReadOnlyList<AgentPerformanceRow> GetAgentPerformance(DateTime from, DateTime to, DateTime now)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectAgentPerformance);
        AddCommonParameters(command, from, to, now);
        command.AddParameter("$agentRole", nameof(EmployeeRole.Agent));
        try
        {
            var rows = new List<AgentPerformanceRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                int hours = reader.GetOrdinal("AverageHours");
                rows.Add(new AgentPerformanceRow(
                    reader.GetInt32("Id"),
                    reader.GetString("FullName"),
                    reader.GetString("DepartmentName"),
                    reader.GetInt32("AssignedCount"),
                    reader.GetInt32("ResolvedCount"),
                    reader.IsDBNull(hours) ? null : (decimal)reader.GetDouble(hours),
                    reader.GetInt32("LateCount")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được báo cáo hiệu suất nhân viên CSKH.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<TicketSlaCount> GetSlaCounts(DateTime from, DateTime to, DateTime now)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectSlaCounts);
        AddCommonParameters(command, from, to, now);
        try
        {
            var rows = new List<TicketSlaCount>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new TicketSlaCount(
                    reader.GetString("Type"),
                    reader.GetInt32("Year"),
                    reader.GetInt32("Month"),
                    reader.GetInt32("CustomerId"),
                    reader.GetInt32("ResolvedOnTime"),
                    reader.GetInt32("ResolvedLate"),
                    reader.GetInt32("OpenOnTime"),
                    reader.GetInt32("OpenOverdue")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được báo cáo phiếu yêu cầu và SLA.", exception);
        }
    }

    private static void AddCommonParameters(SqliteCommand command, DateTime from, DateTime to, DateTime now)
    {
        command.AddParameter("$open", OpenState.StateName);
        command.AddParameter("$inProgress", InProgressState.StateName);
        command.AddParameter("$resolved", ResolvedState.StateName);
        command.AddParameter("$closed", ClosedState.StateName);
        command.AddParameter("$from", from.Date);
        command.AddParameter("$toNext", to.Date.AddDays(1));
        command.AddParameter("$now", now);
    }
}
