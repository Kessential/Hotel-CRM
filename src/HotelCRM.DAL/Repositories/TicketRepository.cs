using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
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
