using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F6.2 / UC08: bookings, check-in, check-out (flow L3) and cancellation (09-giao-dien.md 4.5). The customer care
/// agent may not open it.
/// </summary>
/// <remarks>
/// A booking is made in two steps in one modal: "Tìm phòng" sends the dates and the customer keyword and reopens
/// the modal with the matching customers and the free rooms; "Thực hiện" books. The filters of the grid travel in
/// the address, also on a POST, so a row action keeps them. With <c>?id=</c> the page shows one stay and the hotel
/// services the guest used (F6.3): the grid links each booking to it, and a guest in the house can have a service
/// recorded there.
/// </remarks>
public sealed class frm203_nv_stayModel : PageModel
{
    /// <summary>Customers offered at once in the booking modal; a longer list asks for a more exact keyword.</summary>
    public const int CustomerChoices = 20;

    private readonly StayService _stays;
    private readonly HotelServiceService _hotelServices;

    /// <summary>Creates the page with the request's StayService and HotelServiceService.</summary>
    public frm203_nv_stayModel(StayService stays, HotelServiceService hotelServices)
    {
        _stays = stays;
        _hotelServices = hotelServices;
    }

    /// <summary>Filter: the stay has a night on or after this day.</summary>
    [BindProperty(SupportsGet = true, Name = "from")]
    public DateTime? From { get; set; }

    /// <summary>Filter: the stay starts on or before this day.</summary>
    [BindProperty(SupportsGet = true, Name = "to")]
    public DateTime? To { get; set; }

    /// <summary>Filter: only this status.</summary>
    [BindProperty(SupportsGet = true, Name = "status")]
    public BookingStatus? Status { get; set; }

    /// <summary>Filter: part of the customer's name or phone.</summary>
    [BindProperty(SupportsGet = true, Name = "customer")]
    public string? Customer { get; set; }

    /// <summary>One page of the bookings; null when the request was refused before loading.</summary>
    public PagedResult<BookingRow>? Bookings { get; private set; }

    /// <summary>Customers offered in the booking modal after "Tìm phòng"; empty before.</summary>
    public IReadOnlyList<CustomerRow> Customers { get; private set; } = [];

    /// <summary>How many customers match the keyword, listed or not.</summary>
    public int CustomerCount { get; private set; }

    /// <summary>Free rooms of the chosen dates; null until they have been searched.</summary>
    public IReadOnlyList<Room>? FreeRooms { get; private set; }

    /// <summary>The stay shown on the detail page (<c>?id=</c>), or null on the grid.</summary>
    public BookingRow? Detail { get; private set; }

    /// <summary>The services the guest of <see cref="Detail"/> used, in time order.</summary>
    public IReadOnlyList<ServiceUsageRow> Usages { get; private set; } = [];

    /// <summary>The services offered now: the list of the "Ghi nhận dịch vụ" modal.</summary>
    public IReadOnlyList<HotelService> OfferedServices { get; private set; } = [];

    /// <summary>Fields of the "Ghi nhận dịch vụ" modal.</summary>
    public ServiceInput ServiceForm { get; set; } = new();

    /// <summary>Fields of the booking modal.</summary>
    public BookingInput Input { get; set; } = new();

    /// <summary>Field of the row modals (check in, check out, cancel).</summary>
    public RowInput RowForm { get; set; } = new();

    /// <summary>The filters, sort and page of the address, which the forms and redirects carry along.</summary>
    public Dictionary<string, string> ListQuery => Request.Query
        .Where(pair => pair.Key != "handler")
        .ToDictionary(pair => pair.Key, pair => pair.Value.ToString());

    /// <summary>
    /// The booking grid, or one stay when <paramref name="id"/> is given. An <c>?id=</c> no booking has (a hand-edited
    /// address) shows the grid. A refusal goes back to the home page with the toast.
    /// </summary>
    public IActionResult OnGet(int? id)
    {
        return ErrorHandler.Run(
            this, () => id is null ? ShowPage() : ShowDetail(id.Value), () => RedirectToPage("/frm001_main"));
    }

    /// <summary>
    /// "Thực hiện" of the "Ghi nhận dịch vụ" modal → <see cref="HotelServiceService.RecordUsage"/> for the stay
    /// <paramref name="id"/>; back to that stay.
    /// </summary>
    public IActionResult OnPostRecordService(int id, [Bind(Prefix = nameof(ServiceForm))] ServiceInput serviceForm)
    {
        ServiceForm = serviceForm;
        return ErrorHandler.Run(this, () =>
        {
            if (!ModelState.IsValid)
            {
                return ShowDetail(id);
            }

            _hotelServices.RecordUsage(
                HttpContext.GetActor(), id, serviceForm.ServiceId!.Value, serviceForm.Quantity!.Value);
            TempData[ToastKeys.Success] = $"Đã ghi nhận dịch vụ cho đặt phòng {id}.";
            return RedirectToPage("/frm203_nv_stay", new { id });
        }, () => ErrorHandler.Run(this, () => ShowDetail(id), () => RedirectToPage("/frm001_main")));
    }

    /// <summary>"Tìm phòng": the matching customers and <see cref="StayService.FindAvailableRooms"/> for the dates.</summary>
    public IActionResult OnPostFindRooms([Bind(Prefix = nameof(Input))] BookingInput input)
    {
        Input = input;
        return ErrorHandler.Run(this, () =>
        {
            CheckDates(input);
            LoadChoices();
            return ShowPage();
        }, ShowPageAfterRefusal);
    }

    /// <summary>"Thực hiện" of the booking modal → <see cref="StayService.Book"/>.</summary>
    public IActionResult OnPostBook([Bind(Prefix = nameof(Input))] BookingInput input)
    {
        Input = input;
        return ErrorHandler.Run(this, () =>
        {
            CheckDates(input);
            if (input.CustomerId is null)
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(input.CustomerId)}", "Bấm \"Tìm phòng\" rồi chọn khách.");
            }

            if (input.RoomId is null)
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(input.RoomId)}", "Bấm \"Tìm phòng\" rồi chọn phòng.");
            }

            if (!ModelState.IsValid)
            {
                LoadChoices();
                return ShowPage();
            }

            int bookingId = _stays.Book(
                HttpContext.GetActor(),
                input.CustomerId!.Value,
                input.RoomId!.Value,
                input.CheckInDate!.Value,
                input.CheckOutDate!.Value);
            TempData[ToastKeys.Success] = $"Đã đặt phòng, mã đặt phòng {bookingId}.";
            // The unfiltered list: its first row is the new booking.
            return RedirectToPage("/frm203_nv_stay");
        }, () =>
        {
            // The room may have been taken since the search, so the modal offers the rooms free now.
            return ErrorHandler.Run(this, () =>
            {
                LoadChoices();
                return ShowPage();
            }, ShowPageAfterRefusal);
        });
    }

    /// <summary>"Nhận phòng" on a row → <see cref="StayService.CheckIn"/>.</summary>
    public IActionResult OnPostCheckIn([Bind(Prefix = nameof(RowForm))] RowInput rowForm)
    {
        return RunRowAction(rowForm, bookingId =>
        {
            _stays.CheckIn(HttpContext.GetActor(), bookingId);
            return $"Đã nhận phòng cho đặt phòng {bookingId}.";
        });
    }

    /// <summary>"Trả phòng" on a row → <see cref="StayService.CheckOut"/> (flow L3).</summary>
    public IActionResult OnPostCheckOut([Bind(Prefix = nameof(RowForm))] RowInput rowForm)
    {
        return RunRowAction(rowForm, bookingId =>
        {
            CheckOutResult result = _stays.CheckOut(HttpContext.GetActor(), bookingId);
            string upgrade = result.Upgraded ? $" Khách lên hạng {result.TierName}." : "";
            return $"Đã trả phòng, cộng {Fmt.Number(result.Points)} điểm.{upgrade}";
        });
    }

    /// <summary>"Hủy" on a row → <see cref="StayService.Cancel"/>.</summary>
    public IActionResult OnPostCancel([Bind(Prefix = nameof(RowForm))] RowInput rowForm)
    {
        return RunRowAction(rowForm, bookingId =>
        {
            _stays.Cancel(HttpContext.GetActor(), bookingId);
            return $"Đã hủy đặt phòng {bookingId}.";
        });
    }

    /// <summary>Vietnamese name of a booking status.</summary>
    public static string StatusText(BookingStatus status)
    {
        return status switch
        {
            BookingStatus.Reserved => "Đã đặt",
            BookingStatus.CheckedIn => "Đang ở",
            BookingStatus.CheckedOut => "Đã trả phòng",
            _ => "Đã hủy",
        };
    }

    /// <summary>Badge of a booking status.</summary>
    public static StatusBadge Badge(BookingStatus status)
    {
        Tone tone = status switch
        {
            BookingStatus.Reserved => Tone.Info,
            BookingStatus.CheckedIn => Tone.Warning,
            BookingStatus.CheckedOut => Tone.Neutral,
            _ => Tone.Danger,
        };
        return new StatusBadge(StatusText(status), tone);
    }

    /// <summary>Values "Ghi nhận dịch vụ" puts in the empty modal: one unit.</summary>
    public static string ServiceDefaults()
    {
        return JsonSerializer.Serialize(new Dictionary<string, string> { ["ServiceForm.Quantity"] = "1" });
    }

    /// <summary>Values a row button puts in its modal (form.js).</summary>
    public static string RowValues(BookingRow row)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["RowForm.BookingId"] = row.Id.ToString(CultureInfo.InvariantCulture),
        });
    }

    /// <summary>Title of a row modal shown again after a refused POST: names the booking.</summary>
    public string RowTitle(string question)
    {
        return RowForm.BookingId is int id ? $"{question} {id}?" : $"{question}?";
    }

    private IActionResult RunRowAction(RowInput rowForm, Func<int, string> action)
    {
        RowForm = rowForm;
        return ErrorHandler.Run(this, () =>
        {
            if (rowForm.BookingId is not int bookingId)
            {
                TempData[ToastKeys.Error] = "Yêu cầu thiếu mã đặt phòng.";
                return RedirectToPage("/frm203_nv_stay", ListQuery);
            }

            TempData[ToastKeys.Success] = action(bookingId);
            return RedirectToPage("/frm203_nv_stay", ListQuery);
        }, ShowPageAfterRefusal);
    }

    // The page-side check of the dates; the Domain checks them again.
    private void CheckDates(BookingInput input)
    {
        if (input.CheckInDate is { } checkIn && input.CheckOutDate is { } checkOut && checkOut.Date <= checkIn.Date)
        {
            ModelState.AddModelError($"{nameof(Input)}.{nameof(input.CheckOutDate)}", "Ngày trả phòng phải sau ngày nhận phòng.");
        }
    }

    // The lists of the booking modal. Rooms are searched only for two good dates.
    private void LoadChoices()
    {
        PagedResult<CustomerRow> found = _stays.SearchCustomers(
            Input.CustomerKeyword, new PageRequest(1, CustomerChoices, nameof(CustomerRow.FullName)));
        Customers = found.Items;
        CustomerCount = found.TotalCount;

        bool datesAreGood = ModelState.GetFieldValidationState($"{nameof(Input)}.{nameof(Input.CheckInDate)}")
                != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
            && ModelState.GetFieldValidationState($"{nameof(Input)}.{nameof(Input.CheckOutDate)}")
                != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid;
        if (datesAreGood && Input.CheckInDate is { } checkIn && Input.CheckOutDate is { } checkOut)
        {
            FreeRooms = _stays.FindAvailableRooms(checkIn, checkOut);
        }
    }

    private IActionResult ShowDetail(int id)
    {
        Employee actor = HttpContext.GetActor();
        // As the grid: this page is closed to the agent (09-giao-dien.md 4.2).
        actor.EnsureCanManageStays();

        Detail = _stays.FindStay(id);
        if (Detail is null)
        {
            return RedirectToPage("/frm203_nv_stay", new { id = (int?)null });
        }

        Usages = _hotelServices.GetUsages(id);
        OfferedServices = _hotelServices.GetCatalog().Where(service => service.IsActive).ToList();
        return Page();
    }

    private IActionResult ShowPage()
    {
        Employee actor = HttpContext.GetActor();
        // The reads below check no permission; this page is closed to the agent (09-giao-dien.md 4.2).
        actor.EnsureCanManageStays();

        PageRequest page = TableQuery.Read(Request);
        if (page.Sort is null)
        {
            // Newest bookings first until a column is chosen.
            page = new PageRequest(page.Page, page.Size, nameof(BookingRow.Id), descending: true);
        }

        Bookings = _stays.Search(new BookingFilter(From, To, Status, Customer), page);
        return Page();
    }

    // After a refused POST the page is shown again, so the grid is loaded again. That load is refused too when the
    // employee may not open the page (a request sent by hand): then go home.
    private IActionResult ShowPageAfterRefusal()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>Booking form fields (BM5).</summary>
    public sealed class BookingInput
    {
        /// <summary>Part of the name or phone of the guest, to fill the customer list.</summary>
        public string? CustomerKeyword { get; set; }

        /// <summary>Guest chosen in the list; required to book.</summary>
        public int? CustomerId { get; set; }

        /// <summary>Arrival day.</summary>
        [Required(ErrorMessage = "Chọn ngày nhận phòng.")]
        public DateTime? CheckInDate { get; set; }

        /// <summary>Departure day.</summary>
        [Required(ErrorMessage = "Chọn ngày trả phòng.")]
        public DateTime? CheckOutDate { get; set; }

        /// <summary>Free room chosen in the list; required to book.</summary>
        public int? RoomId { get; set; }
    }

    /// <summary>Form of the "Ghi nhận dịch vụ" modal.</summary>
    public sealed class ServiceInput
    {
        /// <summary>Service chosen in the list.</summary>
        [Required(ErrorMessage = "Chọn dịch vụ.")]
        public int? ServiceId { get; set; }

        /// <summary>Units used.</summary>
        [Required(ErrorMessage = "Nhập số lượng.")]
        [Range(1, 1000, ErrorMessage = "Số lượng phải từ 1 đến 1.000.")]
        public int? Quantity { get; set; }
    }

    /// <summary>Form of the row modals.</summary>
    public sealed class RowInput
    {
        /// <summary>Booking of the row.</summary>
        public int? BookingId { get; set; }
    }
}
