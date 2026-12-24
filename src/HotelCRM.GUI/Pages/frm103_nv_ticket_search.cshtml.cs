using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Factories;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F3.1 / UC03: the ticket grid with 7 filters, sorting and paging done by the database, and assignment by hand or
/// automatic (09-giao-dien.md 3.5). Every role may look; only the manager and the administrator assign. The filters
/// travel in the address (GET), also through an assignment, so going back or sharing a link keeps the result.
/// </summary>
public sealed class frm103_nv_ticket_searchModel : PageModel
{
    /// <summary>Value of the "Nhân viên" filter for tickets nobody holds.</summary>
    public const string Unassigned = "none";


    private readonly TicketService _tickets;
    private readonly IClock _clock;
    private readonly BusinessSettings _settings;

    /// <summary>Creates the page with the request's TicketService, the clock of the SLA labels and the limits of Q2.</summary>
    public frm103_nv_ticket_searchModel(TicketService tickets, IClock clock, BusinessSettings settings)
    {
        _tickets = tickets;
        _clock = clock;
        _settings = settings;
    }

    /// <summary>Filter 1: stored state name, or null for all.</summary>
    [BindProperty(SupportsGet = true, Name = "state")]
    public string? State { get; set; }

    /// <summary>Filter 2: priority after the boost.</summary>
    [BindProperty(SupportsGet = true, Name = "priority")]
    public TicketPriority? Priority { get; set; }

    /// <summary>Filter 3: kind of ticket (<c>tickets.Type</c>).</summary>
    [BindProperty(SupportsGet = true, Name = "type")]
    public string? Type { get; set; }

    /// <summary>Filter 4: an agent's Id, <see cref="Unassigned"/>, or null for all.</summary>
    [BindProperty(SupportsGet = true, Name = "agent")]
    public string? Agent { get; set; }

    /// <summary>Filter 5: first creation date.</summary>
    [BindProperty(SupportsGet = true, Name = "from")]
    public DateTime? From { get; set; }

    /// <summary>Filter 5: last creation date, the whole day included.</summary>
    [BindProperty(SupportsGet = true, Name = "to")]
    public DateTime? To { get; set; }

    /// <summary>Filter 6: ticket number, title, or the customer's name, phone or email.</summary>
    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Keyword { get; set; }

    /// <summary>Filter 7: only tickets that missed their deadline (Q3).</summary>
    [BindProperty(SupportsGet = true, Name = "late")]
    public bool Late { get; set; }

    /// <summary>
    /// Value of the "Trạng thái" filter for Open and InProgress tickets together: the list of an agent's own work,
    /// opened from the frm104 menu entry. A choice of the same box, so picking another state replaces it (review
    /// of PR #84: a hidden "active" field used to stay and leave the grid empty).
    /// </summary>
    public const string ActiveStates = "active";

    /// <summary>One page of tickets and the counts; null when the dates are wrong or the request was refused.</summary>
    public TicketSearchResult<TicketRow>? Result { get; private set; }

    /// <summary>Active agents with their load: the "Nhân viên" filter and the "Giao cho" box.</summary>
    public IReadOnlyList<AgentLoadRow> Agents { get; private set; } = [];

    /// <summary>The kinds of ticket, for the "Loại" filter.</summary>
    public IReadOnlyList<TicketFactory> Types { get; private set; } = [];

    /// <summary>
    /// Whether the "Phân công" column is shown (Q6); the service checks again. Roles that never assign do not
    /// see it at all, rather than a column of locked buttons.
    /// </summary>
    public bool CanAssign { get; private set; }

    /// <summary>
    /// Whether the filters are the agent's own unfinished tickets, the list the frm104 menu entry opens: the
    /// page then says so, and the empty list says the agent holds none.
    /// </summary>
    public bool ShowsOwnTickets { get; private set; }

    /// <summary>Tickets an agent may hold at once (Q2), for "đang giữ n/5".</summary>
    public int MaxActiveTickets { get; private set; }

    /// <summary>Time the page was loaded, for the SLA labels.</summary>
    public DateTime Now { get; private set; }

    /// <summary>Fields of the assignment modal.</summary>
    public AssignInput AssignForm { get; set; } = new();

    /// <summary>The filters, sort and page of the address, which the assignment form and its redirect carry along.</summary>
    public Dictionary<string, string> ListQuery => Request.Query
        .Where(pair => pair.Key != "handler")
        .ToDictionary(pair => pair.Key, pair => pair.Value.ToString());

    /// <summary>The grid. A refusal (database error) goes back home with the toast.</summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>
    /// "Thực hiện" of the assignment modal: no agent chosen ("Tự động") → <see cref="TicketService.AutoAssign"/>,
    /// otherwise <see cref="TicketService.AssignManually"/>. A refusal (agent full, ticket closed meanwhile) opens
    /// the modal again with the toast.
    /// </summary>
    public IActionResult OnPostAssign([Bind(Prefix = nameof(AssignForm))] AssignInput assignForm)
    {
        AssignForm = assignForm;
        return ErrorHandler.Run(this, () =>
        {
            // An AgentId that is not a number binds to null, which would read as "Tự động". Only the modal's own
            // fields count: a wrong filter in the address must not block an assignment.
            if (ModelState.GetFieldValidationState(nameof(AssignForm)) == ModelValidationState.Invalid
                || assignForm.TicketId is not int ticketId)
            {
                return ShowPage();
            }

            Employee actor = HttpContext.GetActor();
            if (assignForm.AgentId is int agentId)
            {
                _tickets.AssignManually(actor, ticketId, agentId);
            }
            else
            {
                _tickets.AutoAssign(actor, ticketId);
            }

            string? agentName = _tickets.GetDetail(actor, ticketId).AssignedAgentName;
            TempData[ToastKeys.Success] = $"Đã giao phiếu yêu cầu {ticketId} cho {agentName}.";
            return RedirectToPage(ListQuery.ToDictionary(pair => pair.Key, pair => (object?)pair.Value));
        }, ShowPageAfterRefusal);
    }

    /// <summary>A line of the "Giao cho" box: "Trần Văn Bình · Kỹ thuật · đang giữ 1/5", "· đủ 5 phiếu" when full.</summary>
    public string AgentText(AgentLoadRow agent)
    {
        string full = CanTake(agent) ? "" : $" · đủ {MaxActiveTickets} phiếu";
        return $"{agent.FullName} · {agent.DepartmentName} · đang giữ {agent.ActiveCount}/{MaxActiveTickets}{full}";
    }

    /// <summary>Whether an agent can be chosen: not full (Q2; the service checks again).</summary>
    public bool CanTake(AgentLoadRow agent)
    {
        return agent.ActiveCount < MaxActiveTickets;
    }

    /// <summary>Values the row's "Phân công" button puts in the modal: the ticket.</summary>
    public static string AssignValues(TicketRow row)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            [$"{nameof(AssignForm)}.{nameof(AssignInput.TicketId)}"] = row.Ticket.Id.ToString(CultureInfo.InvariantCulture),
        });
    }

    /// <summary>Title of the modal for a row: number, kind and current holder (09-giao-dien.md 3.5, head of the modal).</summary>
    public static string AssignTitle(TicketRow row)
    {
        string holder = row.AgentName is null ? "chưa giao" : $"đang giao {row.AgentName}";
        return $"Phân công phiếu yêu cầu {row.Ticket.Id} ({row.TypeName}, {holder})";
    }

    private IActionResult ShowPage()
    {
        Employee actor = HttpContext.GetActor();
        Now = _clock.Now;
        Agents = _tickets.GetAgentLoads();
        Types = _tickets.GetTicketTypes();
        CanAssign = actor.CanAssign();
        // Only the filters of the menu entry: with another filter set, an empty list does not mean the agent holds
        // nothing (review of PR #104).
        ShowsOwnTickets = State == ActiveStates && Agent == actor.Id.ToString(CultureInfo.InvariantCulture)
            && Priority is null && string.IsNullOrEmpty(Type) && From is null && To is null
            && string.IsNullOrWhiteSpace(Keyword) && !Late;
        MaxActiveTickets = _settings.MaxActiveTickets;

        if (From is not null && To is not null && To < From)
        {
            ModelState.AddModelError(nameof(To), "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
            return Page();
        }

        int? agentId = int.TryParse(Agent, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? id : null;
        var filter = new TicketFilter(
            StateName: string.IsNullOrEmpty(State) || State == ActiveStates ? null : State,
            ActiveOnly: State == ActiveStates,
            Priority: Priority,
            TypeKey: string.IsNullOrEmpty(Type) ? null : Type,
            AgentId: agentId,
            UnassignedOnly: Agent == Unassigned,
            From: From,
            To: To,
            Keyword: string.IsNullOrWhiteSpace(Keyword) ? null : Keyword.Trim(),
            OverdueOnly: Late);
        Result = _tickets.Search(actor, filter, TableQuery.Read(Request));
        return TableQuery.PastLastPage(Request, Result.Rows) ?? Page();
    }

    // After a refused assignment the grid and the modal are drawn again; if even that is refused, go home.
    private IActionResult ShowPageAfterRefusal()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>Fields of the assignment modal (InputModel of the GUI).</summary>
    public sealed class AssignInput
    {
        /// <summary>The ticket of the row whose button opened the modal.</summary>
        public int? TicketId { get; set; }

        /// <summary>Chosen agent; empty for "Tự động" (Q2).</summary>
        public int? AgentId { get; set; }
    }
}
