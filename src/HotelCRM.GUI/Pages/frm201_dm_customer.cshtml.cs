using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F5.1, F5.2 / UC07: customer records and the 360 profile, Master-Detail (09-giao-dien.md 4.3). Without <c>?id=</c>
/// the page lists the customers; with it, it shows one customer with four tabs: stays, interactions, point ledger and
/// tickets. Every role reads; what a role may not do is a locked button with a line saying why.
/// </summary>
/// <remarks>
/// The page has two forms with fields (customer, interaction). Each handler binds only its own form as a handler
/// parameter with its own prefix, so the required fields of the form that was not sent are not checked.
/// </remarks>
public sealed class frm201_dm_customerModel : PageModel
{
    /// <summary>Tab "Lưu trú", the one shown when the address names none.</summary>
    public const string StayTab = "stays";

    /// <summary>Tab "Tương tác".</summary>
    public const string InteractionTab = "interactions";

    /// <summary>Tab "Sổ điểm".</summary>
    public const string LedgerTab = "ledger";

    /// <summary>Tab "Phiếu yêu cầu".</summary>
    public const string TicketTab = "tickets";

    private const int CitizenIdLength = 12;
    private const int PassportMinLength = 6;
    private const int PassportMaxLength = 9;

    private readonly CustomerService _customers;
    private readonly IClock _clock;

    /// <summary>Creates the page with the request's CustomerService and the app clock, for the date of birth.</summary>
    public frm201_dm_customerModel(CustomerService customers, IClock clock)
    {
        _customers = customers;
        _clock = clock;
    }

    /// <summary>Filter: part of the name, phone, email or identity number.</summary>
    [BindProperty(SupportsGet = true, Name = "keyword")]
    public string? Keyword { get; set; }

    /// <summary>The search box of the top bar, which sends <c>?q=</c> here; used when there is no keyword.</summary>
    [BindProperty(SupportsGet = true, Name = "q")]
    public string? TopBarKeyword { get; set; }

    /// <summary>Filter: one tier name.</summary>
    [BindProperty(SupportsGet = true, Name = "tier")]
    public string? TierName { get; set; }

    /// <summary>Filter: exact nationality.</summary>
    [BindProperty(SupportsGet = true, Name = "nationality")]
    public string? Nationality { get; set; }

    /// <summary>Filter: only customers who agreed to receive offers.</summary>
    [BindProperty(SupportsGet = true, Name = "consent")]
    public bool ConsentOnly { get; set; }

    /// <summary>One page of customers: the Master table; null on the detail page or when refused.</summary>
    public PagedResult<CustomerRow>? Customers { get; private set; }

    /// <summary>The profile on the detail page (<c>?id=</c>), or null on the list.</summary>
    public CustomerProfile? Profile { get; private set; }

    /// <summary>Tab of the detail page.</summary>
    public string Tab { get; private set; } = StayTab;

    /// <summary>Whether the employee may add and edit customers and record interactions (Q6).</summary>
    public bool CanEdit { get; private set; }

    /// <summary>Whether the employee may delete customers (Q6).</summary>
    public bool CanDelete { get; private set; }

    /// <summary>Fields of the add/edit customer modal (BM4).</summary>
    public CustomerInput Input { get; set; } = new();

    /// <summary>Fields of the interaction modal (F5.2.5).</summary>
    public InteractionInput InteractionForm { get; set; } = new();

    /// <summary>The filters, sort and page of the address, which the add form carries along.</summary>
    public Dictionary<string, string> ListQuery => Request.Query
        .Where(pair => pair.Key is not ("handler" or "id"))
        .ToDictionary(pair => pair.Key, pair => pair.Value.ToString());

    /// <summary>Every tier name, lowest first, for the filter.</summary>
    public static IEnumerable<string> TierNames
    {
        get
        {
            for (MembershipTier? tier = new StandardTier(); tier is not null; tier = tier.Next())
            {
                yield return tier.Name;
            }
        }
    }

    /// <summary>
    /// The list (<paramref name="id"/> null) or the profile of one customer. A refusal goes back to the parent page
    /// with the toast: home for the list, the list for a customer.
    /// </summary>
    public IActionResult OnGet(int? id, string? tab)
    {
        Tab = tab ?? StayTab;
        return ErrorHandler.Run(this, () => ShowPage(id), () => id is null
            ? RedirectToPage("/frm001_main")
            : RedirectToPage("/frm201_dm_customer", new { id = (int?)null }));
    }

    /// <summary>"Thêm khách" → <see cref="CustomerService.Create"/>; on success, the profile of the new customer.</summary>
    public IActionResult OnPostCreate([Bind(Prefix = nameof(Input))] CustomerInput input)
    {
        Input = input;
        return ErrorHandler.Run(this, () =>
        {
            CheckCustomer(input);
            if (!ModelState.IsValid)
            {
                return ShowPage(null);
            }

            int id = _customers.Create(HttpContext.GetActor(), input.ToDraft());
            TempData[ToastKeys.Success] = $"Đã thêm khách {input.FullName!.Trim()}, mã KH {id}.";
            return RedirectToPage("/frm201_dm_customer", new { id });
        }, () => ShowPageAfterRefusal(null));
    }

    /// <summary>"Sửa" on the profile → <see cref="CustomerService.Update"/> for the customer <paramref name="id"/>.</summary>
    public IActionResult OnPostUpdate(int id, [Bind(Prefix = nameof(Input))] CustomerInput input)
    {
        Input = input;
        return ErrorHandler.Run(this, () =>
        {
            CheckCustomer(input);
            if (!ModelState.IsValid)
            {
                return ShowPage(id);
            }

            _customers.Update(HttpContext.GetActor(), id, input.ToDraft());
            TempData[ToastKeys.Success] = $"Đã lưu hồ sơ khách {input.FullName!.Trim()}.";
            return RedirectToPage("/frm201_dm_customer", new { id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>"Xóa" on the profile → <see cref="CustomerService.Delete"/> (Q13); on success, back to the list.</summary>
    public IActionResult OnPostDelete(int id)
    {
        return ErrorHandler.Run(this, () =>
        {
            _customers.Delete(HttpContext.GetActor(), id);
            TempData[ToastKeys.Success] = $"Đã xóa khách có mã KH {id}.";
            return RedirectToPage("/frm201_dm_customer", new { id = (int?)null });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>"Ghi tương tác" → <see cref="CustomerService.AddInteraction"/>; back to the interaction tab.</summary>
    public IActionResult OnPostAddInteraction(int id, [Bind(Prefix = nameof(InteractionForm))] InteractionInput interactionForm)
    {
        InteractionForm = interactionForm;
        Tab = InteractionTab;
        return ErrorHandler.Run(this, () =>
        {
            if (!ModelState.IsValid)
            {
                return ShowPage(id);
            }

            _customers.AddInteraction(
                HttpContext.GetActor(), id, interactionForm.Channel!.Value, interactionForm.Summary!);
            TempData[ToastKeys.Success] = "Đã ghi tương tác.";
            return RedirectToPage("/frm201_dm_customer", new { id, tab = InteractionTab });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>Vietnamese name of a contact channel.</summary>
    public static string ChannelText(ContactChannel channel)
    {
        return channel switch
        {
            ContactChannel.FrontDesk => "Tại quầy",
            ContactChannel.Phone => "Điện thoại",
            ContactChannel.Email => "Email",
            _ => "Hệ thống",
        };
    }

    /// <summary>What a ledger line points at: the booking, the ticket or the redemption of its reason.</summary>
    public static string LedgerLink(Domain.Loyalty.PointLedgerRow line)
    {
        if (line.BookingId is int booking)
        {
            return $"Đặt phòng {booking}";
        }

        if (line.TicketId is int ticket)
        {
            return $"Phiếu yêu cầu {ticket}";
        }

        return line.RedemptionId is int redemption ? $"Lượt đổi {redemption}" : "—";
    }

    /// <summary>Values the "Sửa" button puts in the customer modal (form.js).</summary>
    public static string CustomerValues(Customer customer)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["Input.FullName"] = customer.FullName,
            ["Input.Phone"] = customer.Phone,
            ["Input.Email"] = customer.Email,
            ["Input.IdentityNumber"] = customer.IdentityNumber,
            ["Input.Nationality"] = customer.Nationality,
            // A date field takes yyyy-MM-dd.
            ["Input.DateOfBirth"] = customer.DateOfBirth?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
            ["Input.MarketingConsent"] = customer.MarketingConsent ? "true" : "false",
            ["Input.Notes"] = customer.Notes,
        });
    }

    /// <summary>Values the "Thêm khách" button puts in the empty modal: the usual nationality.</summary>
    public static string NewCustomerValues()
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["Input.Nationality"] = Customer.VietnameseNationality,
        });
    }

    // The page-side checks of 09-giao-dien.md 4.3, so the message sits next to the field; the Domain checks again.
    private void CheckCustomer(CustomerInput input)
    {
        if (!string.IsNullOrWhiteSpace(input.Phone) && !Person.IsValidPhone(input.Phone.Trim()))
        {
            ModelState.AddModelError($"{nameof(Input)}.{nameof(input.Phone)}", "Số điện thoại gồm 10 chữ số, bắt đầu bằng 0.");
        }

        if (!string.IsNullOrWhiteSpace(input.Email) && !Person.IsValidEmail(input.Email.Trim()))
        {
            ModelState.AddModelError($"{nameof(Input)}.{nameof(input.Email)}", "Email không đúng dạng.");
        }

        string identity = input.IdentityNumber?.Trim() ?? "";
        bool vietnamese = string.Equals(
            input.Nationality?.Trim(), Customer.VietnameseNationality, StringComparison.OrdinalIgnoreCase);
        if (vietnamese && identity.Length > 0 && (identity.Length != CitizenIdLength || !identity.All(char.IsAsciiDigit)))
        {
            ModelState.AddModelError($"{nameof(Input)}.{nameof(input.IdentityNumber)}", "Số CCCD gồm đúng 12 chữ số.");
        }

        // Small letters are accepted: the Domain stores the number in capitals.
        bool foreign = !vietnamese && !string.IsNullOrWhiteSpace(input.Nationality);
        if (foreign && identity.Length > 0
            && (identity.Length is < PassportMinLength or > PassportMaxLength || !identity.All(char.IsAsciiLetterOrDigit)))
        {
            ModelState.AddModelError($"{nameof(Input)}.{nameof(input.IdentityNumber)}",
                $"Số hộ chiếu gồm {PassportMinLength} đến {PassportMaxLength} ký tự, chỉ chữ A–Z và số.");
        }

        if (input.DateOfBirth?.Date > _clock.Now.Date)
        {
            ModelState.AddModelError($"{nameof(Input)}.{nameof(input.DateOfBirth)}", "Ngày sinh không được sau ngày hiện tại.");
        }
    }

    private IActionResult ShowPage(int? id)
    {
        Employee actor = HttpContext.GetActor();
        CanEdit = actor.CanEditCustomers();
        CanDelete = actor.CanDeleteCustomers();

        if (id is int customerId)
        {
            Profile = _customers.GetProfile(customerId);
            return Page();
        }

        Keyword ??= TopBarKeyword;
        Customers = _customers.Search(
            new CustomerFilter(Keyword, string.IsNullOrWhiteSpace(TierName) ? null : TierName, Nationality, ConsentOnly),
            TableQuery.Read(Request));
        return TableQuery.PastLastPage(Request, Customers) ?? Page();
    }

    // After a refused POST the modal opens again over the page, so the page's data is loaded again. If that load is
    // refused too (the customer is gone), go to the list.
    private IActionResult ShowPageAfterRefusal(int? id)
    {
        return ErrorHandler.Run(this, () => ShowPage(id), () => RedirectToPage("/frm201_dm_customer", new { id = (int?)null }));
    }

    /// <summary>Customer form fields (BM4); InputModel of the GUI, not the Customer entity.</summary>
    public sealed class CustomerInput
    {
        /// <summary>Full name.</summary>
        [Required(ErrorMessage = "Nhập họ tên.")]
        public string? FullName { get; set; }

        /// <summary>Phone number.</summary>
        [Required(ErrorMessage = "Nhập số điện thoại.")]
        public string? Phone { get; set; }

        /// <summary>Email address.</summary>
        [Required(ErrorMessage = "Nhập email.")]
        public string? Email { get; set; }

        /// <summary>Citizen ID card or passport number.</summary>
        [Required(ErrorMessage = "Nhập số CCCD hoặc hộ chiếu.")]
        public string? IdentityNumber { get; set; }

        /// <summary>Nationality.</summary>
        [Required(ErrorMessage = "Nhập quốc tịch.")]
        public string? Nationality { get; set; }

        /// <summary>Date of birth; optional.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Whether the customer agrees to receive offers.</summary>
        public bool MarketingConsent { get; set; }

        /// <summary>Free text; optional.</summary>
        public string? Notes { get; set; }

        /// <summary>The fields as the service takes them; only called once the required ones are filled.</summary>
        public CustomerDraft ToDraft()
        {
            return new CustomerDraft(
                FullName!, Phone!.Trim(), Email!.Trim(), IdentityNumber!, Nationality!, DateOfBirth,
                MarketingConsent, Notes ?? "");
        }
    }

    /// <summary>Interaction form fields (F5.2.5). The customer is the page's <c>?id=</c>.</summary>
    public sealed class InteractionInput
    {
        /// <summary>How the contact took place; the System channel is not offered.</summary>
        [Required(ErrorMessage = "Chọn kênh liên hệ.")]
        public ContactChannel? Channel { get; set; }

        /// <summary>What happened.</summary>
        [Required(ErrorMessage = "Nhập nội dung tương tác.")]
        public string? Summary { get; set; }
    }
}
