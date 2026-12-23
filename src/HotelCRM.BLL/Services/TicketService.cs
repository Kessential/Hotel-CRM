using HotelCRM.BLL.Factories;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC02 file a ticket, UC03 assign it, UC04 handle it. Each operation that changes a ticket runs in the same
/// order: permission → lookups → the Domain decides → write, and writes exactly one line of the handling log in
/// the same transaction (Q1). The service never names a ticket subclass, a state it moves to, or an observer
/// class: factories, states and the list given to the constructor do that.
/// </summary>
public sealed class TicketService
{
    // "The last 30 days" of the SLA tile on frm001 (09-giao-dien.md 2.2).
    private const int HomeStatsDays = 30;

    private readonly ITicketRepository _tickets;
    private readonly IEmployeeRepository _employees;
    private readonly IDepartmentRepository _departments;
    private readonly IReadOnlyDictionary<string, TicketFactory> _factories;
    private readonly IReadOnlyList<ITicketObserver> _observers;
    private readonly ICustomerDirectory _customers;
    private readonly IStayLookup _stays;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly BusinessSettings _settings;

    /// <summary>Creates the service on the request's repositories and unit of work.</summary>
    /// <param name="tickets">Tickets and their handling log.</param>
    /// <param name="employees">Agents who can receive tickets.</param>
    /// <param name="departments">Handling departments (Q2).</param>
    /// <param name="factories">The table <c>TypeKey</c> → factory built in <c>Program.cs</c>.</param>
    /// <param name="observers">Receivers of every state change, in the order they run (L2).</param>
    /// <param name="customers">Customer subsystem (L1, Q3).</param>
    /// <param name="stays">Stay subsystem (L1, Q4).</param>
    /// <param name="unitOfWork">The request's unit of work, shared with the repositories and observers.</param>
    /// <param name="clock">The current time.</param>
    /// <param name="settings"><c>MaxActiveTickets</c> and <c>ReopenDays</c>.</param>
    public TicketService(
        ITicketRepository tickets,
        IEmployeeRepository employees,
        IDepartmentRepository departments,
        IReadOnlyDictionary<string, TicketFactory> factories,
        IEnumerable<ITicketObserver> observers,
        ICustomerDirectory customers,
        IStayLookup stays,
        IUnitOfWork unitOfWork,
        IClock clock,
        BusinessSettings settings)
    {
        _tickets = tickets;
        _employees = employees;
        _departments = departments;
        _factories = factories;
        _observers = observers.ToList();
        _customers = customers;
        _stays = stays;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _settings = settings;
    }

    /// <summary>
    /// UC02, L1, Q3, Q4: files a ticket. Every role may do it, so no permission is asked. In one transaction:
    /// 1. finds the factory of the chosen kind;
    /// 2. asks the customer subsystem for the SLA figures of the customer's tier;
    /// 3. lets the factory create the ticket (boosted priority and due time, Q3);
    /// 4. asks the stay subsystem whether the chosen room is one the customer is staying in;
    /// 5. lets the ticket check the rules of its kind (<see cref="SupportTicket.Validate"/>);
    /// 6. saves the ticket; the repository writes its Create log line with it.
    /// </summary>
    /// <param name="actor">The logged-in employee, stored as the creator.</param>
    /// <param name="request">What was entered on frm102.</param>
    /// <returns>Number of the new ticket.</returns>
    /// <exception cref="BusinessRuleException">Unknown kind or customer, or the room is not one the customer is staying in.</exception>
    /// <exception cref="ValidationException">Data of the ticket is missing.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public int CreateTicket(Employee actor, NewTicketRequest request)
    {
        return _unitOfWork.Execute(() =>
        {
            TicketFactory factory = TicketFactory.Find(_factories, request.TypeKey);
            CustomerSlaProfile slaProfile = _customers.GetSlaProfile(request.CustomerId);
            SupportTicket ticket = factory.Create(
                request.CustomerId,
                request.Title,
                request.Description,
                request.Priority,
                slaProfile,
                actor.Id,
                _clock.Now,
                request.RoomId);

            bool roomInActiveStay = request.RoomId.HasValue
                && _stays.IsRoomInActiveStay(request.CustomerId, request.RoomId.Value);
            ticket.Validate(roomInActiveStay);

            return _tickets.Add(ticket);
        });
    }

    /// <summary>frm102: customers matching the keyword, from the customer subsystem.</summary>
    /// <param name="keyword">Part of a name, phone number or email.</param>
    public IReadOnlyList<CustomerSummary> FindCustomers(string keyword)
    {
        return _customers.Search(keyword);
    }

    /// <summary>frm102: the chosen customer, kept on the page when the search box was emptied before a refusal.</summary>
    /// <param name="customerId">Chosen customer.</param>
    /// <exception cref="BusinessRuleException">No customer has this id.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public CustomerSummary GetCustomer(int customerId)
    {
        return _customers.GetSummary(customerId);
    }

    /// <summary>
    /// frm102, frm103: the kinds of ticket that can be filed, sorted by type key (Complaint, Maintenance,
    /// ServiceRequest). A <c>Dictionary</c> does not promise to keep the order of <c>Program.cs</c>, so the list
    /// is sorted here to stay the same on every run. The page reads each factory's key, name and base hours;
    /// adding a kind adds a choice without touching the page.
    /// </summary>
    public IReadOnlyList<TicketFactory> GetTicketTypes()
    {
        return _factories.Values.OrderBy(factory => factory.TypeKey, StringComparer.Ordinal).ToList();
    }

    /// <summary>frm102: the rooms the customer is staying in now (room Id → number), for the room box (Q4).</summary>
    /// <param name="customerId">Chosen customer.</param>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyDictionary<int, string> GetActiveRooms(int customerId)
    {
        return _stays.GetActiveRooms(customerId);
    }

    /// <summary>
    /// frm102, Q3: the deadline a ticket of this kind, customer and priority would get if it were filed now.
    /// 1. finds the factory of the kind (its base hours); 2. asks the customer subsystem for the tier's figures;
    /// 3. lets the Domain raise the priority and compute the deadline, with the functions the ticket's
    /// constructor uses, so the card and the saved ticket cannot disagree.
    /// </summary>
    /// <param name="typeKey">Chosen kind, a key of the factory table.</param>
    /// <param name="customerId">Chosen customer.</param>
    /// <param name="priority">Chosen priority, before the boost.</param>
    /// <exception cref="BusinessRuleException">Unknown kind or customer.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public DueAtPreview PreviewDueAt(string typeKey, int customerId, TicketPriority priority)
    {
        TicketFactory factory = TicketFactory.Find(_factories, typeKey);
        CustomerSlaProfile profile = _customers.GetSlaProfile(customerId);
        TicketPriority raised = SupportTicket.RaisePriority(priority, profile.PriorityBoost);
        DateTime now = _clock.Now;
        DateTime dueAt = SupportTicket.CalculateDueAt(now, factory.BaseSlaHours, raised, profile.SlaFactor);
        return new DueAtPreview(factory.BaseSlaHours, priority, raised, profile.SlaFactor, (dueAt - now).TotalHours, dueAt);
    }

    /// <summary>
    /// frm103: the active agents with the number of tickets each holds (Q2), for the "Nhân viên" filter and the
    /// "Giao cho" box. Every role may look, so no permission is asked.
    /// </summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<AgentLoadRow> GetAgentLoads()
    {
        return _tickets.GetAgentLoads();
    }

    /// <summary>frm103, the "Nhân viên" filter: locked agents whose unfinished tickets wait for another agent.</summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<AgentLoadRow> GetLockedHolders()
    {
        return _tickets.GetLockedHolders();
    }

    /// <summary>
    /// UC03: one page of the ticket grid of frm103. Every role may look, so no permission is asked.
    /// 1. asks the customer subsystem for the customers matching the keyword;
    /// 2. reads the page of tickets and the two counts in one transaction, so no write of another request can
    ///    fall between them;
    /// 3. asks once for the customers of the whole page and once for the numbers of its rooms.
    /// </summary>
    /// <param name="actor">The logged-in employee; not used, as every role may search.</param>
    /// <param name="filter">Values of the filter bar.</param>
    /// <param name="page">Page and order asked for; <see cref="ITicketRepository.Search"/> lists the sort keys.</param>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public TicketSearchResult<TicketRow> Search(Employee actor, TicketFilter filter, PageRequest page)
    {
        IReadOnlyCollection<int> keywordCustomers = _customers.FindIds(filter.Keyword ?? string.Empty);
        TicketSearchResult<TicketMatch> found =
            _unitOfWork.Execute(() => _tickets.Search(filter, keywordCustomers, _clock.Now, page));

        IReadOnlyList<TicketMatch> matches = found.Rows.Items;
        IReadOnlyDictionary<int, CustomerSummary> customers =
            GetCustomersOf(matches.Select(match => match.Ticket));
        IReadOnlyDictionary<int, string> rooms = _stays.GetRoomNumbers(
            matches.Select(match => match.Ticket.RoomId).OfType<int>().Distinct().ToList());

        List<TicketRow> rows = matches
            .Select(match => new TicketRow(
                match.Ticket,
                TicketFactory.Find(_factories, match.Ticket.TypeName).DisplayName,
                customers[match.Ticket.CustomerId],
                match.Ticket.RoomId is int roomId ? rooms[roomId] : null,
                match.AgentName))
            .ToList();
        return new TicketSearchResult<TicketRow>(
            new PagedResult<TicketRow>(rows, found.Rows.TotalCount, page), found.OverdueCount);
    }

    /// <summary>
    /// frm001, "Việc cần làm", and the list of frm104. An employee who may assign tickets (Q6) sees what needs
    /// following up: new unassigned tickets, then tickets still being handled past their deadline, then resolved
    /// tickets waiting to be closed. Everyone else sees the unfinished tickets assigned to them, which is none for a role that
    /// receives no tickets (Q2). Each ticket is listed once, earliest deadline first within its group.
    /// </summary>
    /// <param name="actor">The logged-in employee.</param>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<TodoTicketRow> GetTodoList(Employee actor)
    {
        bool followsUp = actor.CanAssign();
        IReadOnlyList<SupportTicket> tickets = followsUp
            ? _tickets.GetForFollowUp(_clock.Now)
            : _tickets.GetActiveByAgent(actor.Id);
        IReadOnlyDictionary<int, CustomerSummary> customers = GetCustomersOf(tickets);
        // One query for the names of the whole list (frm104 shows who holds each ticket).
        IReadOnlyDictionary<int, string> agents = _employees.GetFullNames(
            tickets.Select(ticket => ticket.AssignedAgentId).OfType<int>().Distinct().ToList());

        return tickets
            .Select(ticket => new TodoTicketRow(
                ticket,
                followsUp ? FollowUpReason(ticket) : TodoReason.Assigned,
                customers[ticket.CustomerId].FullName,
                customers[ticket.CustomerId].TierName,
                ticket.AssignedAgentId is int agentId ? agents.GetValueOrDefault(agentId) : null))
            // OrderBy is stable: inside a group the repository's order (deadline) stays.
            .OrderBy(row => row.Reason)
            .ToList();
    }

    /// <summary>
    /// UC04: one ticket with its customer, room, handling log and the agents it could go to. Every role may
    /// look, so no permission is asked.
    /// </summary>
    /// <param name="actor">The logged-in employee; not used, kept to match the signature fixed in 07 section 3.2.</param>
    /// <param name="ticketId">Ticket number.</param>
    /// <exception cref="BusinessRuleException">There is no such ticket.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public TicketDetail GetDetail(Employee actor, int ticketId)
    {
        SupportTicket ticket = Load(ticketId);
        return new TicketDetail(
            ticket,
            TicketFactory.Find(_factories, ticket.TypeName).DisplayName,
            _customers.GetSummary(ticket.CustomerId),
            _customers.GetSlaProfile(ticket.CustomerId),
            ticket.RoomId.HasValue ? _stays.GetRoomNumber(ticket.RoomId.Value) : null,
            _stays.GetActiveRooms(ticket.CustomerId),
            ticket.AssignedAgentId.HasValue ? _employees.FindById(ticket.AssignedAgentId.Value)?.FullName : null,
            _tickets.GetLog(ticketId),
            _tickets.GetAgentLoads(),
            ticket.ReopenDeadline(_settings.ReopenDays));
    }

    /// <summary>
    /// frm001: tickets not closed and how many of them are overdue, the SLA result of the tickets resolved in
    /// the last 30 days, and the number of tickets of each kind. Every role sees these figures.
    /// </summary>
    /// <param name="actor">The logged-in employee; not used, kept to match the signature fixed in 07 section 3.2.</param>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public TicketHomeStats GetHomeStats(Employee actor)
    {
        DateTime now = _clock.Now;
        return _tickets.GetHomeStats(now, now.AddDays(-HomeStatsDays));
    }

    /// <summary>
    /// frm104, Q2: who <see cref="AutoAssign"/> would choose for the ticket now, read without saving.
    /// 1. asks the actor's permission; 2. loads the ticket, its handling department, that department's agents
    /// and their loads; 3. lets the department find the agent.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not assign tickets.</exception>
    /// <exception cref="BusinessRuleException">There is no such ticket or handling department.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public AutoAssignPreview PreviewAutoAssign(Employee actor, int ticketId)
    {
        actor.EnsureCanAssign();
        SupportTicket ticket = Load(ticketId);
        string code = ticket.HandlingDepartmentCode;
        Department department = _departments.FindByCode(code)
            ?? throw new BusinessRuleException($"Không tìm thấy bộ phận xử lý phiếu yêu cầu {ticketId}.");
        Agent? agent = department.FindAssignee(
            _employees.FindActiveAgents(code), _tickets.CountActiveTicketsByAgent(code), _settings.MaxActiveTickets,
            ticket.AssignedAgentId);
        return new AutoAssignPreview(department.Name, agent?.FullName);
    }

    /// <summary>
    /// UC03, Q2: assigns the ticket to the least loaded agent of the department that handles its kind.
    /// 1. asks the actor's permission; then in one transaction:
    /// 2. loads the ticket, its handling department, that department's agents and their loads;
    /// 3. lets the department pick the agent and the ticket accept the assignment;
    /// 4. saves the ticket and one Assign log line.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not assign tickets.</exception>
    /// <exception cref="BusinessRuleException">
    /// There is no such ticket, nobody in the department other than the current holder can take it, or the
    /// ticket is Resolved or Closed.
    /// </exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void AutoAssign(Employee actor, int ticketId)
    {
        actor.EnsureCanAssign();
        _unitOfWork.Execute(() =>
        {
            SupportTicket ticket = Load(ticketId);
            string code = ticket.HandlingDepartmentCode;
            Department department = _departments.FindByCode(code)
                ?? throw new BusinessRuleException($"Không tìm thấy bộ phận xử lý phiếu yêu cầu {ticketId}.");
            IReadOnlyDictionary<int, int> activeCounts = _tickets.CountActiveTicketsByAgent(code);
            Agent agent = department.PickAssignee(
                _employees.FindActiveAgents(code), activeCounts, _settings.MaxActiveTickets,
                ticket.AssignedAgentId);

            Assign(actor, ticket, agent, activeCounts[agent.Id]);
        });
    }

    /// <summary>
    /// UC03, Q2: assigns the ticket to the chosen agent, of any department.
    /// 1. asks the actor's permission; then in one transaction:
    /// 2. loads the ticket, the agent and the number of tickets the agent holds;
    /// 3. lets the ticket accept the assignment;
    /// 4. saves the ticket and one Assign log line.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not assign tickets.</exception>
    /// <exception cref="BusinessRuleException">
    /// There is no such ticket or active agent, the ticket is Resolved or Closed, it is already assigned to the
    /// agent, or the agent is full.
    /// </exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void AssignManually(Employee actor, int ticketId, int agentId)
    {
        actor.EnsureCanAssign();
        _unitOfWork.Execute(() =>
        {
            SupportTicket ticket = Load(ticketId);
            Agent agent = LoadAgent(agentId);

            Assign(actor, ticket, agent, CountActiveTickets(agent));
        });
    }

    /// <summary>
    /// UC04 A, Q1: Open → InProgress. Whether the actor may do it depends on who the ticket is assigned to,
    /// so the ticket is loaded first, inside the transaction:
    /// 1. loads the ticket; 2. asks the actor's permission on it; 3. lets the ticket start;
    /// 4. saves the ticket and one Start log line.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor is neither the assigned agent nor an administrator.</exception>
    /// <exception cref="BusinessRuleException">There is no such ticket, it is not Open, or nobody is assigned.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void Start(Employee actor, int ticketId)
    {
        _unitOfWork.Execute(() =>
        {
            SupportTicket ticket = Load(ticketId);
            actor.EnsureCanWorkOn(ticket.AssignedAgentId);
            TicketState before = ticket.State;
            DateTime now = _clock.Now;

            ticket.Start(now);

            Save(ticket, actor, TicketAction.Start, before, string.Empty, now);
        });
    }

    /// <summary>
    /// UC04 B, Q1: InProgress → Resolved with a note. As <see cref="Start"/>, the permission depends on the
    /// ticket: 1. loads the ticket; 2. asks the actor's permission on it; 3. lets the ticket resolve;
    /// 4. saves the ticket and one Resolve log line carrying the note.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor is neither the assigned agent nor an administrator.</exception>
    /// <exception cref="ValidationException">The note is empty.</exception>
    /// <exception cref="BusinessRuleException">There is no such ticket, or it is not InProgress.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void Resolve(Employee actor, int ticketId, string note)
    {
        _unitOfWork.Execute(() =>
        {
            SupportTicket ticket = Load(ticketId);
            actor.EnsureCanWorkOn(ticket.AssignedAgentId);
            TicketState before = ticket.State;
            DateTime now = _clock.Now;

            ticket.Resolve(note, now);

            Save(ticket, actor, TicketAction.Resolve, before, note, now);
        });
    }

    /// <summary>
    /// UC04 C, L2, Q1: Resolved → Closed, one transaction for both subsystems.
    /// 1. asks the actor's permission; then in one transaction:
    /// 2. loads the ticket and attaches the observers;
    /// 3. lets the ticket close: the observers run inside this call;
    /// 4. saves the ticket and one Close log line.
    /// An exception at any step, an observer's included, rolls everything back.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not close tickets.</exception>
    /// <exception cref="BusinessRuleException">There is no such ticket, or it is not Resolved.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void Close(Employee actor, int ticketId)
    {
        actor.EnsureCanClose();
        _unitOfWork.Execute(() =>
        {
            SupportTicket ticket = Load(ticketId);
            TicketState before = ticket.State;
            DateTime now = _clock.Now;

            ticket.Close(now);

            Save(ticket, actor, TicketAction.Close, before, string.Empty, now);
        });
    }

    /// <summary>
    /// UC04 D, Q1, Q2: Resolved → InProgress within the reopen window, for the chosen agent.
    /// 1. asks the actor's permission; then in one transaction:
    /// 2. loads the ticket, the agent and the number of tickets the agent holds;
    /// 3. lets the ticket reopen (window, then the agent's load);
    /// 4. saves the ticket and one Reopen log line: the reason, preceded by the agent's name if the ticket
    ///    changed hands.
    /// </summary>
    /// <param name="actor">The logged-in employee.</param>
    /// <param name="ticketId">Ticket number.</param>
    /// <param name="agentId">Agent who will hold the ticket: the current one or another.</param>
    /// <param name="reason">Why it is reopened; optional.</param>
    /// <exception cref="AuthorizationException">The actor may not reopen tickets.</exception>
    /// <exception cref="BusinessRuleException">
    /// There is no such ticket or active agent, the ticket is not Resolved, the window has passed, or the agent is full.
    /// </exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void Reopen(Employee actor, int ticketId, int agentId, string reason)
    {
        actor.EnsureCanReopen();
        _unitOfWork.Execute(() =>
        {
            SupportTicket ticket = Load(ticketId);
            Agent agent = LoadAgent(agentId);
            TicketState before = ticket.State;
            bool changesHands = ticket.AssignedAgentId != agent.Id;
            DateTime now = _clock.Now;

            ticket.Reopen(now, _settings.ReopenDays, agent, CountActiveTickets(agent), _settings.MaxActiveTickets);

            // Trim: an empty reason would leave a trailing space after the agent's name.
            string note = changesHands ? $"Giao cho {agent.FullName}. {reason}".Trim() : reason;
            Save(ticket, actor, TicketAction.Reopen, before, note, now);
        });
    }

    /// <summary>Loads a ticket and attaches the observers: they are not stored with it.</summary>
    private SupportTicket Load(int ticketId)
    {
        SupportTicket ticket = _tickets.FindById(ticketId)
            ?? throw new BusinessRuleException($"Không tìm thấy phiếu yêu cầu {ticketId}.");
        foreach (ITicketObserver observer in _observers)
        {
            ticket.Attach(observer);
        }

        return ticket;
    }

    /// <summary>The customers of many tickets in one call. Every one exists: <c>tickets.CustomerId</c> is a foreign key.</summary>
    private IReadOnlyDictionary<int, CustomerSummary> GetCustomersOf(IEnumerable<SupportTicket> tickets)
    {
        return _customers.GetSummaries(tickets.Select(ticket => ticket.CustomerId).Distinct().ToList());
    }

    /// <summary>
    /// Which group of <see cref="ITicketRepository.GetForFollowUp"/> a ticket is in. A ticket that is both
    /// unassigned and late is listed as unassigned: assigning it is what has to be done.
    /// </summary>
    private static TodoReason FollowUpReason(SupportTicket ticket)
    {
        if (!ticket.State.IsActive)
        {
            return TodoReason.AwaitingClosure;
        }

        return ticket.AssignedAgentId is null ? TodoReason.Unassigned : TodoReason.Overdue;
    }

    /// <summary>Loads an agent who may receive tickets; a locked account or another role is not one.</summary>
    private Agent LoadAgent(int agentId)
    {
        return _employees.FindActiveAgentById(agentId)
            ?? throw new BusinessRuleException($"Không tìm thấy nhân viên CSKH {agentId}.");
    }

    /// <summary>
    /// Q2: Open or InProgress tickets an active agent holds. The department code only selects which agents
    /// are counted; each count is by <c>AssignedAgentId</c>, so it includes tickets of other departments
    /// assigned to the agent by hand.
    /// </summary>
    private int CountActiveTickets(Agent agent)
    {
        return _tickets.CountActiveTicketsByAgent(agent.Department.Code)[agent.Id];
    }

    private void Assign(Employee actor, SupportTicket ticket, Agent agent, int activeCount)
    {
        ticket.AssignTo(agent, activeCount, _settings.MaxActiveTickets);
        // Assigning does not change the state, so the state before is the state after.
        Save(ticket, actor, TicketAction.Assign, ticket.State, $"Giao cho {agent.FullName}.", _clock.Now);
    }

    /// <summary>Saves a changed ticket and the one log line of the action, in the caller's transaction (Q1).</summary>
    private void Save(
        SupportTicket ticket, Employee actor, TicketAction action, TicketState before, string note, DateTime at)
    {
        _tickets.Update(ticket);
        _tickets.AddLog(new TicketLog(ticket.Id, actor.Id, action, before, ticket.State, note, at));
    }
}
