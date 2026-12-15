using System.ComponentModel.DataAnnotations;
using HotelCRM.BLL.Factories;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.GUI.Tickets;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F2.1 / UC02 / BM1: files a ticket (09-giao-dien.md 3.4). Every role may do it. The page works without
/// script: "Tìm" posts the keyword back and the page lists the matching customers, their rooms and the SLA card.
/// frm102.js only makes the same three lists live through the JSON handlers <see cref="OnGetCustomers"/>,
/// <see cref="OnGetActiveRooms"/> and <see cref="OnGetPreview"/>.
/// </summary>
/// <remarks>
/// The page checks only what needs no knowledge of the kind (a customer is chosen, a title is typed). The rules
/// of one kind (a maintenance ticket needs a room, a complaint a description) are the Domain's: they come back
/// as a toast with the fields kept, so a new kind of ticket needs no change here.
/// </remarks>
public sealed class frm102_nv_ticket_createModel : PageModel
{
    private readonly TicketService _tickets;

    /// <summary>Creates the page with the request's TicketService.</summary>
    public frm102_nv_ticket_createModel(TicketService tickets)
    {
        _tickets = tickets;
    }

    /// <summary>The fields of BM1.</summary>
    [BindProperty]
    public TicketInput Input { get; set; } = new();

    /// <summary>The kinds of ticket, from the factory table (Factory Method).</summary>
    public IReadOnlyList<TicketFactory> Types { get; private set; } = [];

    /// <summary>Customers matching <see cref="TicketInput.CustomerKeyword"/>; empty before a search.</summary>
    public IReadOnlyList<CustomerSummary> Customers { get; private set; } = [];

    /// <summary>Rooms the chosen customer is staying in now (Id → number); empty when none is chosen.</summary>
    public IReadOnlyDictionary<int, string> Rooms { get; private set; } = new Dictionary<int, string>();

    /// <summary>Whether the chosen customer is still in the list, so <see cref="Rooms"/> holds their rooms.</summary>
    public bool CustomerListed { get; private set; }

    /// <summary>
    /// Whether the room box shows what the user sent. After "Lập phiếu" a "no room" choice must stay as it was;
    /// only a page drawn for a newly found customer picks their single room (review of PR #104).
    /// </summary>
    public bool KeepsRoomChoice { get; private set; }

    /// <summary>The SLA card; null until a customer is chosen.</summary>
    public DueAtPreview? Preview { get; private set; }

    /// <summary>
    /// An empty form, priority Trung bình and no kind chosen, so a complaint (the strictest kind) is never filed
    /// by leaving the default. A refusal (database error) goes back home.
    /// </summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>"Tìm" without script: the page again with the customers of the keyword.</summary>
    public IActionResult OnPostSearch()
    {
        // Nothing is saved, so the required fields are not checked yet.
        ModelState.Clear();
        return ErrorHandler.Run(this, ShowPage, ShowPageAfterRefusal);
    }

    /// <summary>
    /// "Lập phiếu" → <see cref="TicketService.CreateTicket"/>, then frm104 of the new ticket (09-giao-dien.md 3.4:
    /// every role goes there; the front desk reads it).
    /// </summary>
    public IActionResult OnPostCreate()
    {
        KeepsRoomChoice = true;
        return ErrorHandler.Run(this, () =>
        {
            // The kind's own required fields, asked from its factory (no switch on the kind): the Domain checks
            // them again, but here the message goes next to the field, together with the other fields' errors.
            TicketFactory? type = _tickets.GetTicketTypes().FirstOrDefault(t => t.TypeKey == Input.TypeKey);
            if (type is { RequiresDescription: true } && string.IsNullOrWhiteSpace(Input.Description))
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(TicketInput.Description)}",
                    $"Phiếu {type.DisplayName.ToLowerInvariant()} phải mô tả sự việc.");
            }

            if (type is { RequiresRoom: true } && Input.RoomId is null)
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(TicketInput.RoomId)}",
                    $"Phiếu {type.DisplayName.ToLowerInvariant()} phải chọn phòng.");
            }

            if (!ModelState.IsValid)
            {
                return ShowPage();
            }

            Employee actor = HttpContext.GetActor();
            int id = _tickets.CreateTicket(actor, new NewTicketRequest(
                Input.TypeKey ?? "",
                Input.CustomerId!.Value,
                Input.RoomId,
                Input.Title ?? "",
                Input.Description ?? "",
                Input.Priority));
            DateTime dueAt = _tickets.GetDetail(actor, id).Ticket.DueAt;
            TempData[ToastKeys.Success] = $"Đã lập phiếu yêu cầu {id}, hạn SLA {Fmt.DateAndTime(dueAt)}.";
            return RedirectToPage("/frm104_nv_ticket_process", new { id });
        }, ShowPageAfterRefusal);
    }

    /// <summary>JSON for the customer box: <see cref="TicketService.FindCustomers"/> (L1, at most 20).</summary>
    public IActionResult OnGetCustomers(string? keyword)
    {
        return ErrorHandler.Run(this, () => new JsonResult(_tickets.FindCustomers(keyword ?? "")
            .Select(customer => new { id = customer.Id, text = CustomerText(customer) })), JsonRefusal);
    }

    /// <summary>JSON for the room box: <see cref="TicketService.GetActiveRooms"/> (Q4).</summary>
    public IActionResult OnGetActiveRooms(int customerId)
    {
        return ErrorHandler.Run(this, () => new JsonResult(_tickets.GetActiveRooms(customerId)
            .OrderBy(room => room.Value)
            .Select(room => new { id = room.Key, number = room.Value })), JsonRefusal);
    }

    /// <summary>JSON for the SLA card: <see cref="TicketService.PreviewDueAt"/> (Q3), already worded.</summary>
    public IActionResult OnGetPreview(string? type, int customerId, TicketPriority priority)
    {
        return ErrorHandler.Run(this, () =>
            new JsonResult(PreviewLines(_tickets.PreviewDueAt(type ?? "", customerId, priority))), JsonRefusal);
    }

    /// <summary>A line of the customer box: "Trần Minh Đức · 0901234567 · Gold" (the Id meant nothing to users and cut the line).</summary>
    public static string CustomerText(CustomerSummary customer)
    {
        return $"{customer.FullName} · {customer.Phone} · {customer.TierName}";
    }

    /// <summary>The rows of the SLA card, label → value, the same for the page and the JSON handler.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> PreviewLines(DueAtPreview preview)
    {
        string priority = preview.Priority == preview.RequestedPriority
            ? TicketBadges.PriorityName(preview.Priority)
            : $"{TicketBadges.PriorityName(preview.RequestedPriority)} → {TicketBadges.PriorityName(preview.Priority)}";
        return
        [
            new("Giờ chuẩn", $"{preview.BaseSlaHours} giờ"),
            new("Ưu tiên", priority),
            new("Hệ số hạng", preview.SlaFactor.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))),
            new("Số giờ xử lý", TicketBadges.Duration(TimeSpan.FromHours(preview.Hours))),
            new("Hạn SLA", Fmt.DateAndTime(preview.DueAt)),
        ];
    }

    private IActionResult ShowPage()
    {
        Types = _tickets.GetTicketTypes();
        if (!string.IsNullOrWhiteSpace(Input.CustomerKeyword))
        {
            Customers = _tickets.FindCustomers(Input.CustomerKeyword);
        }

        // A customer chosen before a new search that no longer lists them is dropped, with their room. With the
        // search box emptied there was no new search: the chosen customer stays, alone in the list.
        if (Input.CustomerId is int chosen && string.IsNullOrWhiteSpace(Input.CustomerKeyword))
        {
            Customers = [_tickets.GetCustomer(chosen)];
        }

        if (Input.CustomerId is int customerId && Customers.Any(customer => customer.Id == customerId))
        {
            CustomerListed = true;
            Rooms = _tickets.GetActiveRooms(customerId);
            // The deadline depends on the kind: none chosen yet, no card.
            Preview = Input.TypeKey is null ? null : _tickets.PreviewDueAt(Input.TypeKey, customerId, Input.Priority);
        }

        return Page();
    }

    // After a refused POST the page is drawn again with what was typed. If even that is refused (database
    // down), go home.
    private IActionResult ShowPageAfterRefusal()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    // ErrorHandler put the message in TempData for a toast; a script call has no next page to show it, so the
    // message goes back in the answer instead.
    private IActionResult JsonRefusal()
    {
        object? message = TempData[ToastKeys.Error];
        return new JsonResult(new { error = message }) { StatusCode = StatusCodes.Status400BadRequest };
    }

    /// <summary>The fields of BM1 (InputModel of the GUI, copied into <see cref="NewTicketRequest"/>).</summary>
    public sealed class TicketInput
    {
        /// <summary>Chosen kind: a key of the factory table.</summary>
        [Required(ErrorMessage = "Chọn loại phiếu.")]
        public string? TypeKey { get; set; }

        /// <summary>Text typed in the customer search box; not saved.</summary>
        public string? CustomerKeyword { get; set; }

        /// <summary>Chosen customer.</summary>
        [Required(ErrorMessage = "Chọn khách hàng.")]
        public int? CustomerId { get; set; }

        /// <summary>Chosen room, among the rooms the customer is staying in.</summary>
        public int? RoomId { get; set; }

        /// <summary>Short title.</summary>
        [Required(ErrorMessage = "Cần nhập tiêu đề phiếu yêu cầu.")]
        public string? Title { get; set; }

        /// <summary>Details; required for a complaint (checked by the Domain).</summary>
        public string? Description { get; set; }

        /// <summary>Priority chosen, before the tier boost (Q3).</summary>
        public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    }
}
