using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.GUI.Tickets;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F3.2 / UC04 / BM2: one ticket (Master) with its handling log (Detail), and the four actions of its state
/// (09-giao-dien.md 3.6). Closing runs flow L2: the ticket service closes the ticket, writes the log line and runs
/// the observers of the customer subsystem in one transaction. Each action redirects back to <c>?id=</c>
/// (Post/Redirect/Get), so F5 does not send it again.
/// </summary>
/// <remarks>
/// Which buttons are enabled is asked from the employee's own permissions (Q6) and the ticket's state; it is only
/// the second barrier, TicketService checks again. As on frm101, each POST binds only its own modal's fields.
/// </remarks>
public sealed class frm104_nv_ticket_processModel : PageModel
{
    private readonly TicketService _tickets;
    private readonly IClock _clock;
    private readonly BusinessSettings _settings;

    /// <summary>Creates the page with the request's TicketService, the clock of the SLA labels and the limits of Q1, Q2.</summary>
    public frm104_nv_ticket_processModel(TicketService tickets, IClock clock, BusinessSettings settings)
    {
        _tickets = tickets;
        _clock = clock;
        _settings = settings;
    }

    /// <summary>The ticket on screen; null when the request was refused before loading.</summary>
    public TicketDetail? Detail { get; private set; }

    /// <summary>Time the page was loaded, for the SLA labels.</summary>
    public DateTime Now { get; private set; }

    /// <summary>Whether the employee may start or resolve this ticket: its agent, or the administrator (Q6).</summary>
    public bool CanWork { get; private set; }

    /// <summary>Whether the employee may close and reopen tickets (Q6).</summary>
    public bool CanFinish { get; private set; }

    /// <summary>Whether the days to reopen the resolved ticket are over (Q1); the button is then locked.</summary>
    public bool ReopenExpired { get; private set; }

    /// <summary>What the ticket waits for, or why an action is locked; null when the buttons say enough.</summary>
    public string? Note { get; private set; }

    /// <summary>The list of the menu entry (no ticket in the address): what waits for this employee, by reason.</summary>
    public IReadOnlyList<TodoTab> TodoTabs { get; private set; } = [];

    /// <summary>Field of the resolve modal.</summary>
    public ResolveInput ResolveForm { get; set; } = new();

    /// <summary>Fields of the reopen modal.</summary>
    public ReopenInput ReopenForm { get; set; } = new();

    /// <summary>Fields of the assignment modal (the same modal as frm103).</summary>
    public AssignInput AssignForm { get; set; } = new();

    /// <summary>Whether the employee may assign the ticket here (Q6); the service checks again.</summary>
    public bool CanAssign { get; private set; }

    /// <summary>Who "Tự động" would choose; null when the ticket cannot be assigned from this page.</summary>
    public AutoAssignPreview? AutoPreview { get; private set; }

    /// <summary>
    /// The last "Mở lại" line of the log when the ticket was reopened and is being handled again, so the page
    /// can say why above the previous resolution; null otherwise.
    /// </summary>
    public TicketLogRow? LastReopen { get; private set; }

    /// <summary>
    /// The ticket of <paramref name="id"/>. Without one (the menu entry), the tickets waiting for the employee: to close,
    /// to assign and overdue for whoever follows up, their own unfinished ones for an agent.
    /// A refusal (unknown ticket) goes back to frm103 with the toast.
    /// </summary>
    public IActionResult OnGet(int? id)
    {
        return ErrorHandler.Run(
            this, () => id is null ? ShowList() : ShowPage(id.Value), () => RedirectToPage("/frm103_nv_ticket_search"));
    }

    /// <summary>"Bắt đầu xử lý" → <see cref="TicketService.Start"/>.</summary>
    public IActionResult OnPostStart(int id)
    {
        return ErrorHandler.Run(this, () =>
        {
            _tickets.Start(HttpContext.GetActor(), id);
            TempData[ToastKeys.Success] = $"Đã bắt đầu xử lý phiếu yêu cầu {id}.";
            return RedirectToPage(new { id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>"Thực hiện" of the resolve modal → <see cref="TicketService.Resolve"/>.</summary>
    public IActionResult OnPostResolve(int id, [Bind(Prefix = nameof(ResolveForm))] ResolveInput resolveForm)
    {
        ResolveForm = resolveForm;
        return ErrorHandler.Run(this, () =>
        {
            // [Required] lets "   " through; the Domain would refuse it with a toast, the page says it next to the field.
            if (string.IsNullOrWhiteSpace(resolveForm.Note))
            {
                ModelState.AddModelError($"{nameof(ResolveForm)}.{nameof(resolveForm.Note)}", "Cần nhập ghi chú cách giải quyết.");
                return ShowPage(id);
            }

            _tickets.Resolve(HttpContext.GetActor(), id, resolveForm.Note);
            TempData[ToastKeys.Success] = $"Đã giải quyết phiếu yêu cầu {id}; chờ Quản lý đóng.";
            return RedirectToPage(new { id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>
    /// "Thực hiện" of the close modal → <see cref="TicketService.Close"/> (L2). The points in the toast are read
    /// back from the closed ticket, the number the observer of the customer subsystem has just added.
    /// </summary>
    public IActionResult OnPostClose(int id)
    {
        return ErrorHandler.Run(this, () =>
        {
            Employee actor = HttpContext.GetActor();
            _tickets.Close(actor, id);
            int points = _tickets.GetDetail(actor, id).Ticket.GoodwillPoints;
            TempData[ToastKeys.Success] = $"Đã đóng phiếu yêu cầu {id}; khách được cộng {points} điểm thiện chí.";
            return RedirectToPage(new { id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>"Thực hiện" of the reopen modal → <see cref="TicketService.Reopen"/>.</summary>
    public IActionResult OnPostReopen(int id, [Bind(Prefix = nameof(ReopenForm))] ReopenInput reopenForm)
    {
        ReopenForm = reopenForm;
        return ErrorHandler.Run(this, () =>
        {
            if (!ModelState.IsValid)
            {
                return ShowPage(id);
            }

            _tickets.Reopen(HttpContext.GetActor(), id, reopenForm.AgentId!.Value, reopenForm.Note?.Trim() ?? "");
            TempData[ToastKeys.Success] = $"Đã mở lại phiếu yêu cầu {id}.";
            return RedirectToPage(new { id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>
    /// "Thực hiện" of the assignment modal: no agent chosen ("Tự động") → <see cref="TicketService.AutoAssign"/>,
    /// otherwise <see cref="TicketService.AssignManually"/>; as on frm103.
    /// </summary>
    public IActionResult OnPostAssign(int id, [Bind(Prefix = nameof(AssignForm))] AssignInput assignForm)
    {
        AssignForm = assignForm;
        return ErrorHandler.Run(this, () =>
        {
            // An AgentId that is not a number binds to null, which would read as "Tự động".
            if (!ModelState.IsValid)
            {
                return ShowPage(id);
            }

            Employee actor = HttpContext.GetActor();
            if (assignForm.AgentId is int agentId)
            {
                _tickets.AssignManually(actor, id, agentId);
            }
            else
            {
                _tickets.AutoAssign(actor, id);
            }

            string? agentName = _tickets.GetDetail(actor, id).AssignedAgentName;
            TempData[ToastKeys.Success] = $"Đã giao phiếu yêu cầu {id} cho {agentName}.";
            return RedirectToPage(new { id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>"3,5 giờ" from creation to the last resolution, or "—" when it was never resolved.</summary>
    public string HandlingTime()
    {
        var ticket = Detail!.Ticket;
        return ticket.ResolvedAt is DateTime resolved
            ? (resolved - ticket.CreatedAt).TotalHours.ToString("0.0", CultureInfo.GetCultureInfo("vi-VN")) + " giờ"
            : "—";
    }

    /// <summary>A line of the "Giao cho" box: "Trần Văn Bình · Kỹ thuật · đang giữ 1/5".</summary>
    public string AgentText(AgentLoadRow agent)
    {
        string full = agent.ActiveCount >= _settings.MaxActiveTickets ? $" · đủ {_settings.MaxActiveTickets} phiếu" : "";
        return $"{agent.FullName} · {agent.DepartmentName} · đang giữ {agent.ActiveCount}/{_settings.MaxActiveTickets}{full}";
    }

    /// <summary>Whether an agent can be chosen in the "Giao cho" box: not full (Q2; the service checks again).</summary>
    public bool CanTake(AgentLoadRow agent)
    {
        return agent.ActiveCount < _settings.MaxActiveTickets;
    }

    /// <summary>Default of the reopen modal: the agent holding the ticket.</summary>
    public string ReopenValues()
    {
        var values = new Dictionary<string, string>();
        if (Detail!.Ticket.AssignedAgentId is int agentId)
        {
            values[$"{nameof(ReopenForm)}.{nameof(ReopenInput.AgentId)}"] = agentId.ToString(CultureInfo.InvariantCulture);
        }

        return JsonSerializer.Serialize(values);
    }

    private IActionResult ShowList()
    {
        Employee actor = HttpContext.GetActor();
        Now = _clock.Now;
        ILookup<TodoReason, TodoTicketRow> rows = _tickets.GetTodoList(actor).ToLookup(row => row.Reason);
        (TodoReason Reason, string Label)[] tabs = actor.CanAssign()
            ? [(TodoReason.AwaitingClosure, "Chờ đóng"), (TodoReason.Unassigned, "Chưa phân công"), (TodoReason.Overdue, "Quá hạn")]
            : [(TodoReason.Assigned, "Phiếu của tôi")];
        TodoTabs = tabs.Select(tab => new TodoTab(tab.Reason, tab.Label, rows[tab.Reason].ToList())).ToList();
        return Page();
    }

    private IActionResult ShowPage(int id)
    {
        Employee actor = HttpContext.GetActor();
        Detail = _tickets.GetDetail(actor, id);
        Now = _clock.Now;

        int? assigned = Detail.Ticket.AssignedAgentId;
        CanAssign = actor.CanAssign() && Detail.Ticket.State.IsActive;
        AutoPreview = CanAssign ? _tickets.PreviewAutoAssign(actor, id) : null;
        CanWork = actor.CanWorkOn(assigned);
        CanFinish = actor.CanClose() && actor.CanReopen();
        // A reopened ticket is handled again but still carries its previous resolution (ResolvedAt is kept).
        LastReopen = Detail.Ticket.State.Name == InProgressState.StateName && Detail.Ticket.ResolvedAt is not null
            ? Detail.Log.FirstOrDefault(line => line.Action == TicketAction.Reopen)
            : null;
        ReopenExpired = Detail.ReopenDeadline is DateTime deadline && Now > deadline;
        Note = NoteOf(Detail, assigned is null);
        if (ReopenForm.AgentId is null && assigned is not null)
        {
            ReopenForm.AgentId = assigned;
        }

        return Page();
    }

    // One line under the head of the page. A right the employee does not have is not explained button by button: the line
    // says who does the next step instead.
    private string? NoteOf(TicketDetail detail, bool unassigned)
    {
        switch (detail.Ticket.State.Name)
        {
            case OpenState.StateName when unassigned:
                return CanAssign
                    ? "Phiếu chưa được phân công; bấm \"Phân công\" để giao cho nhân viên."
                    : "Phiếu chưa được phân công; Quản lý sẽ giao cho nhân viên xử lý.";
            case OpenState.StateName or InProgressState.StateName:
                return CanWork ? null : $"{detail.AssignedAgentName} đang giữ phiếu và sẽ xử lý.";
            case ResolvedState.StateName when !CanFinish:
                return "Đã giải quyết, chờ Quản lý đóng phiếu.";
            case ResolvedState.StateName:
                string until = Fmt.DateAndTime(detail.ReopenDeadline!.Value);
                return ReopenExpired
                    ? $"Đã quá {_settings.ReopenDays} ngày sau khi giải quyết (hạn {until}) nên không mở lại được. Khách phản ánh lại thì lập phiếu mới."
                    : $"Mở lại được đến {until}.";
            default:
                return "Phiếu đã đóng, không thay đổi được nữa.";
        }
    }

    // After a refused POST the page and its modal are drawn again. If even loading is refused (the ticket does
    // not exist), go back to the list.
    private IActionResult ShowPageAfterRefusal(int id)
    {
        return ErrorHandler.Run(this, () => ShowPage(id), () => RedirectToPage("/frm103_nv_ticket_search"));
    }

    /// <summary>One tab of the list: the reason the tickets wait for, its caption and the tickets.</summary>
    public sealed record TodoTab(TodoReason Reason, string Label, IReadOnlyList<TodoTicketRow> Rows);

    /// <summary>Field of the resolve modal (UC04 B).</summary>
    public sealed class ResolveInput
    {
        /// <summary>How the request was handled; required, written to the log and to BM2.</summary>
        public string? Note { get; set; }
    }

    /// <summary>Fields of the assignment modal (UC03).</summary>
    public sealed class AssignInput
    {
        /// <summary>Chosen agent; empty for "Tự động" (Q2).</summary>
        public int? AgentId { get; set; }
    }

    /// <summary>Fields of the reopen modal (UC04 D).</summary>
    public sealed class ReopenInput
    {
        /// <summary>Why the ticket is reopened; optional.</summary>
        public string? Note { get; set; }

        /// <summary>Agent who will hold the reopened ticket.</summary>
        [Required(ErrorMessage = "Chọn nhân viên nhận phiếu.")]
        public int? AgentId { get; set; }
    }
}
