using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Stores tickets in <c>tickets</c> and their log in <c>ticket_logs</c>. The sample of writing for the other
/// repositories: <c>INSERT … RETURNING Id</c>, an <c>UPDATE</c> of the columns that can change, and two tables
/// written inside one <see cref="UnitOfWork.Execute{T}"/> (joins the caller's transaction, or opens its own).
/// </summary>
public sealed class TicketRepository : ITicketRepository
{
    private const string SelectTicket = """
        SELECT Id, Type, CustomerId, RoomId, Title, Description, Priority, State, AssignedAgentId,
               CreatedById, CreatedAt, DueAt, ResolvedAt, ResolutionNote, ClosedAt
        FROM tickets
        """;

    private const string InsertTicket = """
        INSERT INTO tickets (Type, CustomerId, RoomId, Title, Description, Priority, State, AssignedAgentId,
                             CreatedById, CreatedAt, DueAt, ResolvedAt, ResolutionNote, ClosedAt)
        VALUES ($type, $customerId, $roomId, $title, $description, $priority, $state, $assignedAgentId,
                $createdById, $createdAt, $dueAt, $resolvedAt, $resolutionNote, $closedAt)
        RETURNING Id;
        """;

    // Only the columns a ticket method can change; the others are get-only in SupportTicket.
    private const string UpdateTicket = """
        UPDATE tickets
        SET State = $state, AssignedAgentId = $assignedAgentId,
            ResolvedAt = $resolvedAt, ResolutionNote = $resolutionNote, ClosedAt = $closedAt
        WHERE Id = $id;
        """;

    private const string InsertLog = """
        INSERT INTO ticket_logs (TicketId, EmployeeId, Action, FromState, ToState, Note, At)
        VALUES ($ticketId, $employeeId, $action, $fromState, $toState, $note, $at);
        """;

    // Q2 load: one row per active agent of the department. LEFT JOIN + COUNT(t.Id) gives 0 to an agent
    // without tickets; the state condition sits in ON (not WHERE) so that it does not drop those agents.
    private const string CountActiveByAgent = """
        SELECT e.Id AS AgentId, COUNT(t.Id) AS ActiveCount
        FROM employees e
        JOIN departments d ON d.Id = e.DepartmentId
        LEFT JOIN tickets t ON t.AssignedAgentId = e.Id AND t.State IN ($open, $inProgress)
        WHERE d.Code = $departmentCode AND e.Role = $agentRole AND e.IsActive = 1
        GROUP BY e.Id;
        """;

    // frm101, tab "Phiếu đang giữ": active tickets whose agent works in the department, any role or lock.
    private const string SelectActiveByDepartment = """
        SELECT t.Id, t.Type, t.CustomerId, t.RoomId, t.Title, t.Description, t.Priority, t.State, t.AssignedAgentId,
               t.CreatedById, t.CreatedAt, t.DueAt, t.ResolvedAt, t.ResolutionNote, t.ClosedAt
        FROM tickets t
        JOIN employees e ON e.Id = t.AssignedAgentId
        WHERE e.DepartmentId = $departmentId AND t.State IN ($open, $inProgress)
        ORDER BY t.DueAt, t.Id;
        """;

    private const string SelectLog = """
        SELECT l.At, e.FullName AS EmployeeName, l.Action, l.FromState, l.ToState, l.Note
        FROM ticket_logs l
        JOIN employees e ON e.Id = l.EmployeeId
        WHERE l.TicketId = $ticketId
        ORDER BY l.At DESC, l.Id DESC;
        """;

    // The same load as CountActiveByAgent, for every department at once and with the names the page shows.
    private const string SelectAgentLoads = """
        SELECT e.Id AS AgentId, e.FullName, d.Name AS DepartmentName, COUNT(t.Id) AS ActiveCount
        FROM employees e
        JOIN departments d ON d.Id = e.DepartmentId
        LEFT JOIN tickets t ON t.AssignedAgentId = e.Id AND t.State IN ($open, $inProgress)
        WHERE e.Role = $agentRole AND e.IsActive = 1
        GROUP BY e.Id
        ORDER BY d.Name, e.FullName;
        """;

    // Two result sets in one command. A comparison is 1 or 0 in SQLite, so SUM counts the rows that match;
    // COALESCE turns the NULL of an empty table into 0. Overdue is the "still being handled" half of Q3
    // (SupportTicket.IsOverdue); dates are stored as yyyy-MM-dd HH:mm:ss, so text order is time order.
    private const string SelectHomeStats = """
        SELECT COALESCE(SUM(State <> $closed), 0) AS NotClosedCount,
               COALESCE(SUM(State IN ($open, $inProgress) AND DueAt < $now), 0) AS OverdueCount,
               COALESCE(SUM(State IN ($resolved, $closed) AND ResolvedAt >= $since), 0) AS ResolvedCount,
               COALESCE(SUM(State IN ($resolved, $closed) AND ResolvedAt >= $since AND ResolvedAt <= DueAt), 0)
                   AS ResolvedOnTimeCount
        FROM tickets;
        SELECT Type, COUNT(*) AS TicketCount FROM tickets GROUP BY Type;
        """;

    private const string SelectExistsForCustomer =
        "SELECT EXISTS (SELECT 1 FROM tickets WHERE CustomerId = $customerId);";

    // Q11: "not closed" includes Resolved, because the customer may still ask to reopen it.
    private const string SelectOpenComplaintCustomers = """
        SELECT DISTINCT CustomerId
        FROM tickets
        WHERE CustomerId IN (SELECT value FROM json_each($ids)) AND Type = $complaint AND State <> $closed;
        """;

    // One row per customer that has a ticket; SUM of a comparison counts the complaints (0 when none).
    private const string SelectCountByCustomer = """
        SELECT CustomerId, COUNT(*) AS TotalCount, SUM(Type = $complaint) AS ComplaintCount
        FROM tickets
        WHERE CustomerId IN (SELECT value FROM json_each($ids))
        GROUP BY CustomerId;
        """;

    private readonly UnitOfWork _unitOfWork;
    private readonly Func<string, TicketSnapshot, SupportTicket> _restore;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    /// <param name="unitOfWork">The request's unit of work.</param>
    /// <param name="restore">
    /// Rebuilds a ticket from its stored <c>Type</c> and values. Program.cs builds it from the table of ticket
    /// factories (BLL), which the DAL cannot reference: <c>(type, snapshot) =&gt; TicketFactory.Find(factories,
    /// type).Restore(snapshot)</c>. An unknown type then fails with the factory's own message.
    /// </param>
    public TicketRepository(UnitOfWork unitOfWork, Func<string, TicketSnapshot, SupportTicket> restore)
    {
        _unitOfWork = unitOfWork;
        _restore = restore;
    }

    /// <inheritdoc />
    public int Add(SupportTicket ticket)
    {
        // Both rows in one Execute: nested in the service's transaction it simply joins it; called alone it
        // commits both or neither. Either way no ticket is ever saved without its Create line.
        return _unitOfWork.Execute(() =>
        {
            int id = Insert(ticket);
            WriteLog(new TicketLog(
                id, ticket.CreatedById, TicketAction.Create, null, ticket.State, string.Empty, ticket.CreatedAt));
            return id;
        });
    }

    /// <inheritdoc />
    public void Update(SupportTicket ticket)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(UpdateTicket);
        command.AddParameter("$id", ticket.Id);
        command.AddParameter("$state", ticket.State.Name);
        command.AddParameter("$assignedAgentId", ticket.AssignedAgentId);
        command.AddParameter("$resolvedAt", ticket.ResolvedAt);
        command.AddParameter("$resolutionNote", ticket.ResolutionNote);
        command.AddParameter("$closedAt", ticket.ClosedAt);
        try
        {
            // No "0 rows" check: the service loaded this ticket in the same transaction (BEGIN IMMEDIATE holds
            // the write lock) and tickets are never deleted, so the row is there.
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không lưu được phiếu yêu cầu {ticket.Id}.", exception);
        }
    }

    /// <inheritdoc />
    public SupportTicket? FindById(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectTicket + " WHERE Id = $id;");
        command.AddParameter("$id", id);
        string type;
        TicketSnapshot snapshot;
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            if (!reader.Read())
            {
                return null;
            }

            type = reader.GetString("Type");
            snapshot = MapSnapshot(reader);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phiếu yêu cầu.", exception);
        }

        return _restore(type, snapshot);
    }

    /// <inheritdoc />
    public IReadOnlyList<SupportTicket> GetByCustomer(int customerId)
    {
        using SqliteCommand command =
            _unitOfWork.CreateCommand(SelectTicket + " WHERE CustomerId = $customerId ORDER BY CreatedAt DESC, Id DESC;");
        command.AddParameter("$customerId", customerId);
        return ReadTickets(command);
    }

    /// <inheritdoc />
    public bool ExistsForCustomer(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectExistsForCustomer);
        command.AddParameter("$customerId", customerId);
        try
        {
            return Convert.ToInt64(command.ExecuteScalar()) == 1;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phiếu yêu cầu.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlySet<int> FindCustomersWithOpenComplaints(IReadOnlyCollection<int> customerIds)
    {
        var found = new HashSet<int>();
        if (customerIds.Count == 0)
        {
            return found;
        }

        using SqliteCommand command = _unitOfWork.CreateCommand(SelectOpenComplaintCustomers);
        command.AddIdList("$ids", customerIds);
        command.AddParameter("$complaint", ComplaintTicket.TypeKey);
        command.AddParameter("$closed", ClosedState.StateName);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                found.Add(reader.GetInt32("CustomerId"));
            }

            return found;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phiếu khiếu nại.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, TicketCounts> CountByCustomer(IReadOnlyCollection<int> customerIds)
    {
        var counts = new Dictionary<int, TicketCounts>();
        if (customerIds.Count == 0)
        {
            return counts;
        }

        using SqliteCommand command = _unitOfWork.CreateCommand(SelectCountByCustomer);
        command.AddIdList("$ids", customerIds);
        command.AddParameter("$complaint", ComplaintTicket.TypeKey);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                counts.Add(
                    reader.GetInt32("CustomerId"),
                    new TicketCounts(reader.GetInt32("TotalCount"), reader.GetInt32("ComplaintCount")));
            }

            return counts;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được số phiếu yêu cầu của khách hàng.", exception);
        }
    }

    /// <inheritdoc />
    public void AddLog(TicketLog log)
    {
        WriteLog(log);
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, int> CountActiveTicketsByAgent(string departmentCode)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(CountActiveByAgent);
        // The two states whose TicketState.IsActive is true (Q2).
        command.AddParameter("$open", OpenState.StateName);
        command.AddParameter("$inProgress", InProgressState.StateName);
        command.AddParameter("$departmentCode", departmentCode);
        command.AddParameter("$agentRole", nameof(EmployeeRole.Agent));
        try
        {
            var counts = new Dictionary<int, int>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                counts.Add(reader.GetInt32("AgentId"), reader.GetInt32("ActiveCount"));
            }

            return counts;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được số phiếu đang giữ của nhân viên.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<SupportTicket> GetActiveByDepartment(int departmentId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectActiveByDepartment);
        command.AddParameter("$departmentId", departmentId);
        command.AddParameter("$open", OpenState.StateName);
        command.AddParameter("$inProgress", InProgressState.StateName);
        return ReadTickets(command);
    }

    /// <inheritdoc />
    public IReadOnlyList<TicketLogRow> GetLog(int ticketId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectLog);
        command.AddParameter("$ticketId", ticketId);
        try
        {
            var rows = new List<TicketLogRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                string? fromState = reader.GetNullableString("FromState");
                rows.Add(new TicketLogRow(
                    At: reader.GetDateTime("At"),
                    EmployeeName: reader.GetString("EmployeeName"),
                    Action: Enum.Parse<TicketAction>(reader.GetString("Action")),
                    FromState: fromState is null ? null : TicketState.FromName(fromState),
                    ToState: TicketState.FromName(reader.GetString("ToState")),
                    Note: reader.GetString("Note")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được nhật ký phiếu yêu cầu {ticketId}.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<AgentLoadRow> GetAgentLoads()
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectAgentLoads);
        command.AddParameter("$open", OpenState.StateName);
        command.AddParameter("$inProgress", InProgressState.StateName);
        command.AddParameter("$agentRole", nameof(EmployeeRole.Agent));
        try
        {
            var rows = new List<AgentLoadRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new AgentLoadRow(
                    reader.GetInt32("AgentId"),
                    reader.GetString("FullName"),
                    reader.GetString("DepartmentName"),
                    reader.GetInt32("ActiveCount")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được số phiếu đang giữ của nhân viên.", exception);
        }
    }

    /// <inheritdoc />
    public TicketHomeStats GetHomeStats(DateTime now, DateTime resolvedSince)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectHomeStats);
        command.AddParameter("$open", OpenState.StateName);
        command.AddParameter("$inProgress", InProgressState.StateName);
        command.AddParameter("$resolved", ResolvedState.StateName);
        command.AddParameter("$closed", ClosedState.StateName);
        command.AddParameter("$now", now);
        command.AddParameter("$since", resolvedSince);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            // An aggregate without GROUP BY always returns one row, even for an empty table.
            reader.Read();
            int notClosed = reader.GetInt32("NotClosedCount");
            int overdue = reader.GetInt32("OverdueCount");
            int resolved = reader.GetInt32("ResolvedCount");
            int onTime = reader.GetInt32("ResolvedOnTimeCount");

            reader.NextResult();
            var countByType = new Dictionary<string, int>();
            while (reader.Read())
            {
                countByType.Add(reader.GetString("Type"), reader.GetInt32("TicketCount"));
            }

            return new TicketHomeStats(notClosed, overdue, resolved, onTime, countByType);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được số liệu phiếu yêu cầu.", exception);
        }
    }

    // Runs a query over the columns of SelectTicket and keeps the order of the rows.
    private IReadOnlyList<SupportTicket> ReadTickets(SqliteCommand command)
    {
        var rows = new List<(string Type, TicketSnapshot Snapshot)>();
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add((reader.GetString("Type"), MapSnapshot(reader)));
            }
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phiếu yêu cầu.", exception);
        }

        // Rebuilt after the reader is closed, as in FindById: an unknown type throws the factory's own message.
        return rows.Select(row => _restore(row.Type, row.Snapshot)).ToList();
    }

    private int Insert(SupportTicket ticket)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertTicket);
        command.AddParameter("$type", ticket.TypeName);
        command.AddParameter("$customerId", ticket.CustomerId);
        command.AddParameter("$roomId", ticket.RoomId);
        command.AddParameter("$title", ticket.Title);
        command.AddParameter("$description", ticket.Description);
        command.AddParameter("$priority", ticket.Priority.ToString());
        command.AddParameter("$state", ticket.State.Name);
        command.AddParameter("$assignedAgentId", ticket.AssignedAgentId);
        command.AddParameter("$createdById", ticket.CreatedById);
        command.AddParameter("$createdAt", ticket.CreatedAt);
        command.AddParameter("$dueAt", ticket.DueAt);
        command.AddParameter("$resolvedAt", ticket.ResolvedAt);
        command.AddParameter("$resolutionNote", ticket.ResolutionNote);
        command.AddParameter("$closedAt", ticket.ClosedAt);
        try
        {
            // RETURNING Id gives the number SQLite chose in the same statement (no second query).
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lưu được phiếu yêu cầu mới.", exception);
        }
    }

    private void WriteLog(TicketLog log)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertLog);
        command.AddParameter("$ticketId", log.TicketId);
        command.AddParameter("$employeeId", log.EmployeeId);
        command.AddParameter("$action", log.Action.ToString());
        command.AddParameter("$fromState", log.FromState?.Name);
        command.AddParameter("$toState", log.ToState.Name);
        command.AddParameter("$note", log.Note);
        command.AddParameter("$at", log.At);
        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không ghi được nhật ký phiếu yêu cầu {log.TicketId}.", exception);
        }
    }

    private static TicketSnapshot MapSnapshot(SqliteDataReader reader)
    {
        return new TicketSnapshot(
            Id: reader.GetInt32("Id"),
            CustomerId: reader.GetInt32("CustomerId"),
            RoomId: reader.GetNullableInt32("RoomId"),
            Title: reader.GetString("Title"),
            Description: reader.GetString("Description"),
            Priority: Enum.Parse<TicketPriority>(reader.GetString("Priority")),
            State: TicketState.FromName(reader.GetString("State")),
            AssignedAgentId: reader.GetNullableInt32("AssignedAgentId"),
            CreatedById: reader.GetInt32("CreatedById"),
            CreatedAt: reader.GetDateTime("CreatedAt"),
            DueAt: reader.GetDateTime("DueAt"),
            ResolvedAt: reader.GetNullableDateTime("ResolvedAt"),
            ResolutionNote: reader.GetNullableString("ResolutionNote"),
            ClosedAt: reader.GetNullableDateTime("ClosedAt"));
    }
}
