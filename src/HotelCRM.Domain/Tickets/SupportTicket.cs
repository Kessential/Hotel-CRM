using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets.States;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// A customer care ticket. Abstract: the kind of ticket is a subclass, not an enum, and each subclass
/// overrides <see cref="BaseSlaHours"/>, <see cref="HandlingDepartmentCode"/>, <see cref="GoodwillPoints"/>
/// and <see cref="Validate"/>.
/// <para>
/// Context of the State pattern (Q1): <see cref="Start"/>, <see cref="Resolve"/>, <see cref="Close"/> and
/// <see cref="Reopen"/> delegate to the current <see cref="TicketState"/>, which decides the next state.
/// Subject of the Observer pattern (L2): observers attached with <see cref="Attach"/> are notified after
/// every state change.
/// </para>
/// The ticket refers to its customer, room and employees by Id only: other aggregates are never held.
/// </summary>
public abstract class SupportTicket : IEntity
{
    private readonly List<ITicketObserver> _observers = new();

    /// <summary>
    /// Creates a new ticket in the Open state with no agent. Q3: the requested priority is raised by
    /// <see cref="CustomerSlaProfile.PriorityBoost"/> levels (never past Urgent) and stored; <see cref="DueAt"/>
    /// is then <see cref="CalculateDueAt"/> with <see cref="CustomerSlaProfile.SlaFactor"/>. Both are fixed from now on.
    /// </summary>
    /// <param name="customerId">Id of the customer the ticket belongs to.</param>
    /// <param name="roomId">Room the ticket is about; optional except for <see cref="MaintenanceTicket"/>.</param>
    /// <param name="title">Short title; required.</param>
    /// <param name="description">Details; may be empty unless the subclass requires it (<see cref="Validate"/>).</param>
    /// <param name="requestedPriority">Priority chosen by the employee, before the tier boost.</param>
    /// <param name="slaProfile">SLA figures of the customer's tier, from <see cref="ICustomerDirectory.GetSlaProfile"/>.</param>
    /// <param name="createdById">Id of the employee who files the ticket (the actor).</param>
    /// <param name="createdAt">Creation time (the service's <see cref="IClock.Now"/>).</param>
    /// <exception cref="ValidationException">The title is empty.</exception>
    protected SupportTicket(
        int customerId,
        int? roomId,
        string title,
        string description,
        TicketPriority requestedPriority,
        CustomerSlaProfile slaProfile,
        int createdById,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ValidationException("Cần nhập tiêu đề phiếu yêu cầu.");
        }

        CustomerId = customerId;
        RoomId = roomId;
        Title = title.Trim();
        Description = description?.Trim() ?? string.Empty;
        CreatedById = createdById;
        CreatedAt = createdAt;
        State = new OpenState();

        Priority = RaisePriority(requestedPriority, slaProfile.PriorityBoost);
        DueAt = CalculateDueAt(slaProfile.SlaFactor);
    }

    /// <summary>Rebuilds a ticket from stored values without running the creation rules again.</summary>
    private protected SupportTicket(TicketSnapshot snapshot)
    {
        Id = snapshot.Id;
        CustomerId = snapshot.CustomerId;
        RoomId = snapshot.RoomId;
        Title = snapshot.Title;
        Description = snapshot.Description;
        Priority = snapshot.Priority;
        State = snapshot.State;
        AssignedAgentId = snapshot.AssignedAgentId;
        CreatedById = snapshot.CreatedById;
        CreatedAt = snapshot.CreatedAt;
        DueAt = snapshot.DueAt;
        ResolvedAt = snapshot.ResolvedAt;
        ResolutionNote = snapshot.ResolutionNote;
        ClosedAt = snapshot.ClosedAt;
    }

    /// <summary>Ticket number given by SQLite; 0 for a ticket that has not been saved yet.</summary>
    public int Id { get; }

    /// <summary>Id of the customer the ticket belongs to.</summary>
    public int CustomerId { get; }

    /// <summary>Id of the room the ticket is about, or null; never null for a <see cref="MaintenanceTicket"/>.</summary>
    public int? RoomId { get; }

    /// <summary>Short title; never empty.</summary>
    public string Title { get; }

    /// <summary>Details of the request; empty when none were given.</summary>
    public string Description { get; }

    /// <summary>Priority after the tier boost of Q3; fixed at creation.</summary>
    public TicketPriority Priority { get; }

    /// <summary>Current state; replaced only by the state classes through <see cref="MoveTo"/>.</summary>
    public TicketState State { get; private set; }

    /// <summary>Id of the agent the ticket is assigned to; null only while the ticket is Open and unassigned.</summary>
    public int? AssignedAgentId { get; private set; }

    /// <summary>Id of the employee who filed the ticket.</summary>
    public int CreatedById { get; }

    /// <summary>Creation time.</summary>
    public DateTime CreatedAt { get; }

    /// <summary>SLA deadline computed at creation (Q3); never recomputed.</summary>
    public DateTime DueAt { get; }

    /// <summary>Time of the most recent resolution; kept when the ticket is reopened.</summary>
    public DateTime? ResolvedAt { get; private set; }

    /// <summary>Note of the most recent resolution; kept when the ticket is reopened.</summary>
    public string? ResolutionNote { get; private set; }

    /// <summary>Time the ticket was closed; null until then.</summary>
    public DateTime? ClosedAt { get; private set; }

    /// <summary>
    /// Value of the <c>tickets.Type</c> column: the <c>TypeKey</c> constant of the subclass
    /// (<c>Complaint</c>, <c>ServiceRequest</c>, <c>Maintenance</c>).
    /// </summary>
    public abstract string TypeName { get; }

    /// <summary>Handling time in hours before the multipliers (Q3): Complaint 24, ServiceRequest 8, Maintenance 12.</summary>
    public abstract int BaseSlaHours { get; }

    /// <summary>Code of the department whose agents handle this kind of ticket (Q2): GUEST, HOUSE or ENG.</summary>
    public abstract string HandlingDepartmentCode { get; }

    /// <summary>Loyalty points the customer receives when the ticket is closed (Q12): 10, or 50 for a complaint.</summary>
    public virtual int GoodwillPoints => 10;

    /// <summary>
    /// Q3: <c>CreatedAt + BaseSlaHours × priority multiplier × slaFactor</c> hours, using the stored (already
    /// boosted) priority. Priority multipliers: Low 2.0, Medium 1.0, High 0.5, Urgent 0.25.
    /// Example: Complaint, High, factor 0.75 gives 24 × 0.5 × 0.75 = 9 hours after creation.
    /// </summary>
    /// <param name="slaFactor">Factor of the customer's tier: Standard 1.0, Silver 0.9, Gold 0.75, VIP 0.5.</param>
    public DateTime CalculateDueAt(double slaFactor)
    {
        return CalculateDueAt(CreatedAt, BaseSlaHours, Priority, slaFactor);
    }

    /// <summary>
    /// Q3, first half: the requested priority raised by <paramref name="boost"/> levels, never past Urgent; a
    /// negative boost raises nothing. Static so frm102 can preview it before the ticket exists, with the same
    /// function the constructor uses.
    /// </summary>
    /// <param name="requested">Priority chosen by the employee.</param>
    /// <param name="boost"><see cref="CustomerSlaProfile.PriorityBoost"/> of the customer's tier.</param>
    public static TicketPriority RaisePriority(TicketPriority requested, int boost)
    {
        return (TicketPriority)Math.Min((int)requested + Math.Max(boost, 0), (int)TicketPriority.Urgent);
    }

    /// <summary>
    /// Q3, second half: <c>createdAt + baseSlaHours × priority multiplier × slaFactor</c> hours. Static for the
    /// same reason as <see cref="RaisePriority"/>; the instance <see cref="CalculateDueAt(double)"/> calls it.
    /// </summary>
    /// <param name="createdAt">Creation time.</param>
    /// <param name="baseSlaHours">Handling time of the kind of ticket (<see cref="BaseSlaHours"/>).</param>
    /// <param name="priority">Priority after <see cref="RaisePriority"/>.</param>
    /// <param name="slaFactor">Factor of the customer's tier.</param>
    public static DateTime CalculateDueAt(DateTime createdAt, int baseSlaHours, TicketPriority priority, double slaFactor)
    {
        return createdAt.AddHours(baseSlaHours * PriorityMultiplier(priority) * slaFactor);
    }

    /// <summary>
    /// Q1: the last moment the ticket may be reopened, <c>ResolvedAt + reopenDays</c>; null when it was never
    /// resolved. Only meaningful while the ticket is Resolved; frm104 shows it next to "Mở lại".
    /// </summary>
    /// <param name="reopenDays"><see cref="BusinessSettings.ReopenDays"/>.</param>
    public DateTime? ReopenDeadline(int reopenDays)
    {
        return ResolvedAt?.AddDays(reopenDays);
    }

    /// <summary>
    /// Q3: whether the ticket missed its deadline, judged by its current state. An Open or InProgress ticket
    /// (a reopened one included) is late when <paramref name="now"/> is after <see cref="DueAt"/>; a Resolved or
    /// Closed ticket is late when <see cref="ResolvedAt"/> is after <see cref="DueAt"/>. Exactly on time is not late.
    /// </summary>
    /// <param name="now">Current time.</param>
    public bool IsOverdue(DateTime now)
    {
        // A Resolved or Closed ticket always has ResolvedAt (CHECK on tickets.ResolvedAt).
        DateTime finishedOrNow = State.IsActive ? now : ResolvedAt!.Value;
        return finishedOrNow > DueAt;
    }

    /// <summary>
    /// Checks the rules of the ticket kind that need looked-up data. The service calls it right after the
    /// factory created the ticket and before saving it, for every kind alike. The base version accepts
    /// everything; a subclass throws only when the ticket breaks a rule of its own kind and changes nothing.
    /// </summary>
    /// <param name="roomInActiveStay">Result of <see cref="IStayLookup.IsRoomInActiveStay"/> for the customer and room; false when no room was given.</param>
    /// <exception cref="ValidationException">Thrown by a subclass: data of the ticket is missing.</exception>
    /// <exception cref="BusinessRuleException">Thrown by a subclass: the looked-up data breaks its rule.</exception>
    public virtual void Validate(bool roomInActiveStay)
    {
    }

    /// <summary>
    /// Q2: assigns or reassigns the ticket while it is Open or InProgress. Checks everything before changing
    /// anything; the state does not change.
    /// </summary>
    /// <param name="agent">Agent who will hold the ticket.</param>
    /// <param name="activeCount">Open or InProgress tickets the agent already holds, counted by the service.</param>
    /// <param name="maxActive"><see cref="BusinessSettings.MaxActiveTickets"/>.</param>
    /// <exception cref="BusinessRuleException">
    /// The ticket is Resolved or Closed, it is already assigned to <paramref name="agent"/>, or the agent
    /// already holds <paramref name="maxActive"/> tickets.
    /// </exception>
    public void AssignTo(Agent agent, int activeCount, int maxActive)
    {
        if (!State.IsActive)
        {
            throw State.Refusal(this, "phân công");
        }

        // Checked before EnsureCanTake: the agent's count already includes this ticket, so a full agent would
        // otherwise be told they hold too many, although nothing would change.
        if (AssignedAgentId == agent.Id)
        {
            throw new BusinessRuleException($"Phiếu yêu cầu {Id} đã giao cho {agent.FullName}.");
        }

        agent.EnsureCanTake(activeCount, maxActive);
        AssignedAgentId = agent.Id;
    }

    /// <summary>Q1: Open to InProgress, once an agent is assigned. Delegates to the current state.</summary>
    /// <param name="now">Time of the change.</param>
    /// <exception cref="BusinessRuleException">The ticket is not Open, or no agent is assigned.</exception>
    public void Start(DateTime now)
    {
        State.Start(this, now);
    }

    /// <summary>Q1: InProgress to Resolved; stores the trimmed note and the time. Delegates to the current state.</summary>
    /// <param name="note">How the request was handled; required.</param>
    /// <param name="now">Time of the change.</param>
    /// <exception cref="ValidationException">The note is empty after trimming.</exception>
    /// <exception cref="BusinessRuleException">The ticket is not InProgress.</exception>
    public void Resolve(string note, DateTime now)
    {
        State.Resolve(this, note, now);
    }

    /// <summary>Q1: Resolved to Closed (L2). A closed ticket never changes again. Delegates to the current state.</summary>
    /// <param name="now">Time of the change.</param>
    /// <exception cref="BusinessRuleException">The ticket is not Resolved.</exception>
    public void Close(DateTime now)
    {
        State.Close(this, now);
    }

    /// <summary>
    /// Q1, Q2: Resolved back to InProgress, assigned to <paramref name="agent"/> (the current agent or another
    /// one), allowed only while <c>now ≤ ResolvedAt + reopenDays</c> and while the agent holds fewer than
    /// <paramref name="maxActive"/> tickets. The old resolution note and time are kept. Delegates to the current state.
    /// </summary>
    /// <param name="now">Time of the change.</param>
    /// <param name="reopenDays"><see cref="BusinessSettings.ReopenDays"/>.</param>
    /// <param name="agent">Agent who will hold the reopened ticket.</param>
    /// <param name="activeCount">Open or InProgress tickets <paramref name="agent"/> already holds.</param>
    /// <param name="maxActive"><see cref="BusinessSettings.MaxActiveTickets"/>.</param>
    /// <exception cref="BusinessRuleException">The ticket is not Resolved, the reopen window has passed, or the agent is full.</exception>
    public void Reopen(DateTime now, int reopenDays, Agent agent, int activeCount, int maxActive)
    {
        State.Reopen(this, now, reopenDays, agent, activeCount, maxActive);
    }

    /// <summary>
    /// Registers an observer notified after every state change. Attaching the same observer twice has no
    /// effect. Observers are not stored: the ticket service attaches them to every ticket it loads.
    /// </summary>
    public void Attach(ITicketObserver observer)
    {
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    /// <summary>
    /// For the state classes: replaces the current state, then notifies every observer (L2) with one
    /// <see cref="TicketStateChange"/>. The record carries state names (<see cref="TicketState.Name"/>), not this
    /// ticket, so observers of the other subsystem never see a class of <c>Domain/Tickets</c>.
    /// </summary>
    internal void MoveTo(TicketState next, DateTime now)
    {
        TicketState previous = State;
        State = next;
        var change = new TicketStateChange(Id, CustomerId, Title, previous.Name, next.Name, now, GoodwillPoints);
        foreach (ITicketObserver observer in _observers.ToArray())
        {
            observer.OnStateChanged(change);
        }
    }

    /// <summary>For <see cref="ResolvedState"/>: the agent of a reopened ticket.</summary>
    internal void RecordAssignment(int agentId)
    {
        AssignedAgentId = agentId;
    }

    /// <summary>For <see cref="InProgressState"/>: stores the resolution note and time.</summary>
    internal void RecordResolution(string note, DateTime now)
    {
        ResolutionNote = note;
        ResolvedAt = now;
    }

    /// <summary>For <see cref="ResolvedState"/>: stores the closing time.</summary>
    internal void RecordClosure(DateTime now)
    {
        ClosedAt = now;
    }

    /// <summary>SLA multiplier of a priority level (Q3): Low 2.0, Medium 1.0, High 0.5, Urgent 0.25.</summary>
    private static double PriorityMultiplier(TicketPriority priority)
    {
        return priority switch
        {
            TicketPriority.Low => 2.0,
            TicketPriority.Medium => 1.0,
            TicketPriority.High => 0.5,
            TicketPriority.Urgent => 0.25,
            _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "Unknown ticket priority."),
        };
    }
}
