using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Tickets kept in memory for the unit tests of the ticket service and EmployeeService. It records what the
/// service saved; the loads and the active tickets of a department are what the test declares. The read
/// queries are checked on the real repository.
/// </summary>
internal sealed class FakeTicketRepository : ITicketRepository
{
    private readonly Dictionary<int, SupportTicket> _tickets = new();
    private readonly Dictionary<int, List<SupportTicket>> _activeByDepartment = new();
    private readonly List<SupportTicket> _added = new();
    private readonly List<SupportTicket> _updated = new();
    private readonly List<TicketLog> _logs = new();

    /// <summary>New tickets passed to <see cref="Add"/>, in order.</summary>
    public IReadOnlyList<SupportTicket> Added => _added;

    /// <summary>Tickets passed to <see cref="Update"/>, in order.</summary>
    public IReadOnlyList<SupportTicket> Updated => _updated;

    /// <summary>Lines passed to <see cref="AddLog"/>, in order.</summary>
    public IReadOnlyList<TicketLog> Logs => _logs;

    /// <summary>What <see cref="CountActiveTicketsByAgent"/> returns, for every department.</summary>
    public Dictionary<int, int> ActiveCounts { get; } = new();

    /// <summary>Stores a ticket that already has its number.</summary>
    public void Put(SupportTicket ticket)
    {
        _tickets.Add(ticket.Id, ticket);
    }

    /// <summary>Gives the tickets <see cref="GetActiveByDepartment"/> returns for a department.</summary>
    public void PutActive(int departmentId, params SupportTicket[] tickets)
    {
        _activeByDepartment[departmentId] = tickets.ToList();
    }

    public int Add(SupportTicket ticket)
    {
        _added.Add(ticket);
        return _added.Count;
    }

    public void Update(SupportTicket ticket)
    {
        _updated.Add(ticket);
    }

    public SupportTicket? FindById(int id)
    {
        return _tickets.GetValueOrDefault(id);
    }

    public void AddLog(TicketLog log)
    {
        _logs.Add(log);
    }

    public IReadOnlyDictionary<int, int> CountActiveTicketsByAgent(string departmentCode)
    {
        return ActiveCounts;
    }

    public IReadOnlyList<SupportTicket> GetActiveByDepartment(int departmentId)
    {
        return _activeByDepartment.GetValueOrDefault(departmentId) ?? [];
    }

    public IReadOnlyList<TicketLogRow> GetLog(int ticketId)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<AgentLoadRow> GetAgentLoads()
    {
        throw new NotSupportedException();
    }

    public TicketHomeStats GetHomeStats(DateTime now, DateTime resolvedSince)
    {
        throw new NotSupportedException();
    }

    public bool ExistsForCustomer(int customerId)
    {
        throw new NotSupportedException();
    }

    public IReadOnlySet<int> FindCustomersWithOpenComplaints(IReadOnlyCollection<int> customerIds)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<SupportTicket> GetByCustomer(int customerId)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyDictionary<int, TicketCounts> CountByCustomer(IReadOnlyCollection<int> customerIds)
    {
        throw new NotSupportedException();
    }
}
