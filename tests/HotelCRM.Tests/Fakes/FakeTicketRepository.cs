using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Tickets kept in memory for the unit tests of the ticket service and EmployeeService. It records what the
/// service saved; the loads, the active tickets and the results of the lists are what the test declares. The
/// read queries are checked on the real repository.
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

    /// <summary>What <see cref="Search"/> returns.</summary>
    public TicketSearchResult<TicketMatch>? SearchResult { get; set; }

    /// <summary>The arguments of the last <see cref="Search"/> call.</summary>
    public (TicketFilter Filter, IReadOnlyCollection<int> KeywordCustomers, DateTime Now, PageRequest Page)? Searched { get; private set; }

    /// <summary>What <see cref="GetActiveByAgent"/> returns, employee Id → tickets.</summary>
    public Dictionary<int, List<SupportTicket>> ActiveByAgent { get; } = new();

    /// <summary>What <see cref="GetForFollowUp"/> returns.</summary>
    public List<SupportTicket> ForFollowUp { get; } = new();

    /// <summary>The time of the last <see cref="GetForFollowUp"/> call; null when it was never called.</summary>
    public DateTime? FollowUpAsOf { get; private set; }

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

    public IReadOnlyList<AgentLoadRow> GetLockedHolders()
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

    public TicketSearchResult<TicketMatch> Search(
        TicketFilter filter, IReadOnlyCollection<int> keywordCustomerIds, DateTime now, PageRequest page)
    {
        Searched = (filter, keywordCustomerIds, now, page);
        return SearchResult ?? throw new NotSupportedException();
    }

    public IReadOnlyList<SupportTicket> GetActiveByAgent(int agentId)
    {
        return ActiveByAgent.GetValueOrDefault(agentId) ?? [];
    }

    public IReadOnlyList<SupportTicket> GetForFollowUp(DateTime now)
    {
        FollowUpAsOf = now;
        return ForFollowUp;
    }
}
