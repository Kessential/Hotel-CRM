using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// Stores tickets (<c>tickets</c>) and their handling log (<c>ticket_logs</c>). The log is part of the ticket
/// (composition, ON DELETE CASCADE, <c>06-erd.md</c> section 2.9), so both tables are one aggregate behind one
/// interface. Implemented by the DAL (TicketRepository). Every method runs in the transaction of the
/// caller's <see cref="Interfaces.IUnitOfWork.Execute(System.Action)"/> when one is open.
/// </summary>
public interface ITicketRepository
{
    /// <summary>
    /// Saves a new ticket together with its Create log line (actor <see cref="SupportTicket.CreatedById"/>, no
    /// state before, <see cref="SupportTicket.State"/> after, at <see cref="SupportTicket.CreatedAt"/>): both rows
    /// or neither, so every ticket has a Create line. Returns the ticket number given by SQLite.
    /// <paramref name="ticket"/> keeps Id 0; load it with <see cref="FindById"/> when the saved ticket is needed.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database refused the rows or could not be written.</exception>
    int Add(SupportTicket ticket);

    /// <summary>
    /// Saves what the ticket's methods can change: state, assigned agent, resolution time and note, closing
    /// time. The other columns are fixed at creation. The caller loaded the ticket in the same transaction.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database refused the row or could not be written.</exception>
    void Update(SupportTicket ticket);

    /// <summary>
    /// Returns the ticket with the given number as the subclass registered for its <c>tickets.Type</c>, rebuilt
    /// without running the creation rules, or null when there is none (the service then says it was not found).
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No ticket kind is registered for the stored type.</exception>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    SupportTicket? FindById(int id);

    /// <summary>Adds one line to the handling log of a ticket (one per action after Create, Q1).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database refused the row or could not be written.</exception>
    void AddLog(TicketLog log);

    /// <summary>
    /// Q2: the active agents of a department (role Agent, not locked) with the number of Open or InProgress
    /// tickets each one holds, 0 included. One query; the service picks the agent and the ticket decides.
    /// </summary>
    /// <param name="departmentCode">Code of the department, e.g. <see cref="SupportTicket.HandlingDepartmentCode"/>.</param>
    /// <returns>Agent Id → active ticket count; empty when the department has no active agent.</returns>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyDictionary<int, int> CountActiveTicketsByAgent(string departmentCode);

    /// <summary>
    /// frm101: the Open or InProgress tickets assigned to the employees of a department (locked ones included),
    /// earliest deadline first, each rebuilt as its registered subclass. One query.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No ticket kind is registered for a stored type.</exception>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<SupportTicket> GetActiveByDepartment(int departmentId);

    /// <summary>frm104: the handling log of a ticket with the employees' names, newest first. One query.</summary>
    /// <returns>Empty when there is no ticket with this number.</returns>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<TicketLogRow> GetLog(int ticketId);

    /// <summary>
    /// frm104 "Giao cho": every active agent (role Agent, not locked) of every department with their Open or
    /// InProgress ticket count, 0 included, ordered by department name then agent name. One query.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<AgentLoadRow> GetAgentLoads();

    /// <summary>
    /// Locked agents who still hold Open or InProgress tickets, by name. They can be given no more tickets, so
    /// <see cref="GetAgentLoads"/> leaves them out; the filter of frm103 needs them to find what must be reassigned.
    /// </summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    IReadOnlyList<AgentLoadRow> GetLockedHolders();

    /// <summary>frm001: the ticket figures of the home page, counted in the database.</summary>
    /// <param name="now">Time the overdue tickets are judged at.</param>
    /// <param name="resolvedSince">Start of the period of the two "resolved" figures.</param>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    TicketHomeStats GetHomeStats(DateTime now, DateTime resolvedSince);

    /// <summary>L5, Q13: whether the customer has at least one ticket, in any state. One query.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    bool ExistsForCustomer(int customerId);

    /// <summary>
    /// L4, Q11: the customers among <paramref name="customerIds"/> who have a complaint ticket that is not Closed
    /// (a Resolved one still counts). One query; none for an empty list.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlySet<int> FindCustomersWithOpenComplaints(IReadOnlyCollection<int> customerIds);

    /// <summary>
    /// frm201: every ticket of a customer, newest first, each rebuilt as its registered subclass. One query.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No ticket kind is registered for a stored type.</exception>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<SupportTicket> GetByCustomer(int customerId);

    /// <summary>
    /// L6: the number of tickets and of complaint tickets of each of the given customers. A customer without
    /// tickets is left out. One query; none for an empty list.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyDictionary<int, TicketCounts> CountByCustomer(IReadOnlyCollection<int> customerIds);

    /// <summary>
    /// frm103: one page of the tickets matching <paramref name="filter"/>, with the assigned employees' names,
    /// and the two counts over every match. One command: a counting statement and a <c>LIMIT/OFFSET</c> one.
    /// Sort keys: <c>id</c>, <c>created</c>, <c>priority</c> (Low to Urgent), <c>state</c> (Open to Closed),
    /// <c>due</c>; any other key, or none, lists the newest tickets first.
    /// </summary>
    /// <param name="filter">Values of the filter bar.</param>
    /// <param name="keywordCustomerIds">
    /// Customers matching <see cref="TicketFilter.Keyword"/>, looked up by the caller because the customers are
    /// not this subsystem's table; ignored when there is no keyword.
    /// </param>
    /// <param name="now">Time the overdue tickets are judged at.</param>
    /// <param name="page">Page and order asked for.</param>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No ticket kind is registered for a stored type.</exception>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    TicketSearchResult<TicketMatch> Search(
        TicketFilter filter, IReadOnlyCollection<int> keywordCustomerIds, DateTime now, PageRequest page);

    /// <summary>frm001: the Open or InProgress tickets assigned to an employee, earliest deadline first. One query.</summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No ticket kind is registered for a stored type.</exception>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<SupportTicket> GetActiveByAgent(int agentId);

    /// <summary>
    /// frm001: the tickets a manager has to follow up: Open and unassigned, Open or InProgress past their
    /// deadline, and Resolved (waiting to be closed). Earliest deadline first. One query.
    /// </summary>
    /// <param name="now">Time the deadlines are judged at.</param>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No ticket kind is registered for a stored type.</exception>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<SupportTicket> GetForFollowUp(DateTime now);
}
