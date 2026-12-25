using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Customers;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F6.2 / UC08: bookings, check-in, check-out (flow L3) and cancellation (09-giao-dien.md 4.5). The customer care
/// agent may not open it.
/// </summary>
/// <remarks>
/// A booking is made in one modal: booking.js asks <see cref="OnGetCustomers"/> for suggestions while the guest's
/// name is typed and <see cref="OnGetFreeRooms"/> when both dates are set; "Thực hiện" books. The filters of the grid
/// travel in the address, also on a POST, so a row action keeps them. With <c>?id=</c> the page shows one stay and the hotel
/// services the guest used (F6.3): the grid links each booking to it, and a guest in the house can have a service
/// recorded there.
/// </remarks>
public sealed class frm203_nv_stayModel : PageModel
{
    /// <summary>Customers suggested at once in the booking modal; a longer list asks for a more exact keyword.</summary>
    public const int CustomerChoices = 8;

    // TempData key of the room clicked on the room map, read once by the next GET.
    private const string BookRoomKey = "frm203.bookRoom";

    private readonly StayService _stays;
    private readonly HotelServiceService _hotelServices;
    private readonly IClock _clock;

    /// <summary>Creates the page with the request's StayService and HotelServiceService, and the app clock.</summary>
    public frm203_nv_stayModel(StayService stays, HotelServiceService hotelServices, IClock clock)
    {
        _stays = stays;
        _hotelServices = hotelServices;
        _clock = clock;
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

    /// <summary>
    /// Links above the grid to the receptionist's work of the day: each is a set of the filters, so it is one
    /// click instead of three fields. Built with the grid.
    /// </summary>
    public IReadOnlyList<QuickView> QuickViews { get; private set; } = [];

    /// <summary>The day of the grid, from the clock: marks the guests past their check-out day.</summary>
    public DateTime Today { get; private set; }

    /// <summary>One page of the bookings; null when the request was refused before loading.</summary>
    public PagedResult<BookingRow>? Bookings { get; private set; }

    /// <summary>Free rooms of the dates, for the modal shown again after a refused POST; null otherwise.</summary>
    public IReadOnlyList<RoomChoice>? FreeRooms { get; private set; }

    /// <summary>The booking modal opens with the page: a free room was clicked on the room map of frm202.</summary>
    public bool OpenBooking { get; private set; }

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
    public BookingRowInput RowForm { get; set; } = new();

    /// <summary>The filters, sort and page of the address, which the forms and redirects carry along.</summary>
    public Dictionary<string, string> ListQuery => Request.Query
        .Where(pair => pair.Key != "handler")
        .ToDictionary(pair => pair.Key, pair => pair.Value.ToString());

    /// <summary>
    /// The booking grid, or one stay when <paramref name="id"/> is given. An <c>?id=</c> no booking has (a hand-edited
    /// address) shows the grid with a toast. A refusal goes back to the home page with the toast.
    /// </summary>
    /// <param name="id">The stay to show, or null for the grid.</param>
    /// <param name="room">
    /// A free room clicked on the room map of frm202: the grid opens with the booking modal, that room chosen for
    /// tonight. The room goes through TempData and the page redirects to its plain address, so a refresh does not
    /// open the modal again and the sort, page and "Xóa lọc" links of the grid do not carry the room along.
    /// </param>
    public IActionResult OnGet(int? id, int? room)
    {
        if (room is not null)
        {
            TempData[BookRoomKey] = room.Value;
            return RedirectToPage("/frm203_nv_stay", new { id = (int?)null, room = (int?)null });
        }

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
                HttpContext.GetActor(), id, serviceForm.ServiceId!.Value, serviceForm.Quantity!.Value,
                serviceForm.ExpectedUsageCount);
            TempData[ToastKeys.Success] = $"Đã ghi nhận dịch vụ cho đặt phòng {id}.";
            return RedirectToPage("/frm203_nv_stay", new { id });
        }, () => ErrorHandler.Run(this, () => ShowDetail(id), () => RedirectToPage("/frm001_main")));
    }

    /// <summary>
    /// Suggestions of the booking modal (JSON): at most <see cref="CustomerChoices"/> customers matching
    /// <paramref name="keyword"/> and how many match in all. Fewer than two characters suggest nobody.
    /// </summary>
    public IActionResult OnGetCustomers(string? keyword)
    {
        return ErrorHandler.Run(this, () =>
        {
            // The service checks too; this line also refuses the short keyword, which never reaches it.
            Employee actor = HttpContext.GetActor();
            actor.EnsureCanManageStays();
            if (keyword is null || keyword.Trim().Length < 2)
            {
                return new JsonResult(new { items = Array.Empty<object>(), total = 0 });
            }

            PagedResult<CustomerRow> found = _stays.SearchCustomers(
                actor, keyword, new PageRequest(1, CustomerChoices, nameof(CustomerRow.FullName)));
            return new JsonResult(new
            {
                items = found.Items.Select(row => new { id = row.Id, label = $"{row.FullName} · {row.Phone} · {row.TierName}" }),
                total = found.TotalCount,
            });
        }, RefusedJson);
    }

    /// <summary>The rooms free for the two dates (JSON), each with its price for those nights.</summary>
    public IActionResult OnGetFreeRooms(DateTime? checkIn, DateTime? checkOut)
    {
        return ErrorHandler.Run(this, () =>
        {
            HttpContext.GetActor().EnsureCanManageStays();
            return checkIn is { } from && checkOut is { } to
                ? new JsonResult(new { rooms = RoomChoices(from, to) })
                : new JsonResult(new { rooms = Array.Empty<RoomChoice>() });
        }, RefusedJson);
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
                ModelState.AddModelError($"{nameof(Input)}.{nameof(input.CustomerId)}", "Chọn một khách trong danh sách gợi ý.");
            }

            if (input.RoomId is null)
            {
                ModelState.AddModelError($"{nameof(Input)}.{nameof(input.RoomId)}", "Chọn phòng.");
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
            // The room may have been taken since it was listed, so the modal offers the rooms free now.
            return ErrorHandler.Run(this, () =>
            {
                LoadChoices();
                return ShowPage();
            }, ShowPageAfterRefusal);
        });
    }

    /// <summary>"Nhận phòng" on a row → <see cref="StayService.CheckIn"/>.</summary>
    public IActionResult OnPostCheckIn([Bind(Prefix = nameof(RowForm))] BookingRowInput rowForm)
    {
        return RunRowAction(rowForm, bookingId => StayActions.CheckIn(_stays, HttpContext.GetActor(), bookingId));
    }

    /// <summary>"Trả phòng" on a row → <see cref="StayService.CheckOut"/> (flow L3).</summary>
    public IActionResult OnPostCheckOut([Bind(Prefix = nameof(RowForm))] BookingRowInput rowForm)
    {
        return RunRowAction(rowForm, bookingId => StayActions.CheckOut(_stays, HttpContext.GetActor(), bookingId));
    }

    /// <summary>"Hủy" on a row → <see cref="StayService.Cancel"/>.</summary>
    public IActionResult OnPostCancel([Bind(Prefix = nameof(RowForm))] BookingRowInput rowForm)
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
    public static string ServiceDefaults(int usageCount)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["ServiceForm.Quantity"] = "1",
            ["ServiceForm.ExpectedUsageCount"] = usageCount.ToString(CultureInfo.InvariantCulture),
        });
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

    private IActionResult RunRowAction(BookingRowInput rowForm, Func<int, string> action)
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

    // The room list of the modal shown again. Rooms are searched only for two good dates.
    private void LoadChoices()
    {
        bool datesAreGood = ModelState.GetFieldValidationState($"{nameof(Input)}.{nameof(Input.CheckInDate)}")
                != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
            && ModelState.GetFieldValidationState($"{nameof(Input)}.{nameof(Input.CheckOutDate)}")
                != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid;
        if (datesAreGood && Input.CheckInDate is { } checkIn && Input.CheckOutDate is { } checkOut)
        {
            FreeRooms = RoomChoices(checkIn, checkOut);
        }
    }

    // One place for the texts of a free room, used by the page and by the JSON answer.
    private IReadOnlyList<RoomChoice> RoomChoices(DateTime checkIn, DateTime checkOut)
    {
        return _stays.FindAvailableRooms(HttpContext.GetActor(), checkIn, checkOut)
            .Select(room => new RoomChoice(
                room.Id,
                $"{room.Number} – {room.RoomType.Name} – {Fmt.Money(room.RoomType.PricePerNight)}",
                $"{Fmt.Date(checkIn)} → {Fmt.Date(checkOut)}: {(checkOut.Date - checkIn.Date).Days} đêm × "
                    + $"{Fmt.Money(room.RoomType.PricePerNight)} = {Fmt.Money(room.PriceFor(checkIn, checkOut))} đ "
                    + "(tiền phòng dự kiến)"))
            .ToList();
    }

    // A refused JSON request: the sentence goes into the answer. Reading TempData also removes it, so the toast
    // does not show up later on another page.
    private IActionResult RefusedJson()
    {
        return new JsonResult(new { error = TempData[ToastKeys.Error] }) { StatusCode = StatusCodes.Status400BadRequest };
    }

    private IActionResult ShowDetail(int id)
    {
        Employee actor = HttpContext.GetActor();
        // As the grid: this page is closed to the agent (09-giao-dien.md 4.2).
        actor.EnsureCanManageStays();

        Detail = _stays.FindStay(actor, id);
        if (Detail is null)
        {
            TempData[ToastKeys.Error] = $"Không tìm thấy đặt phòng {id}.";
            return RedirectToPage("/frm203_nv_stay", new { id = (int?)null });
        }

        Usages = _hotelServices.GetUsages(id);
        OfferedServices = _hotelServices.GetCatalog().Where(service => service.IsActive).ToList();
        return Page();
    }

    private IActionResult ShowPage()
    {
        // Read before the permission check, so a refused room does not stay in the TempData cookie.
        object? offeredRoom = TempData[BookRoomKey];
        Employee actor = HttpContext.GetActor();
        // This page is closed to the agent (09-giao-dien.md 4.2); the service checks again.
        actor.EnsureCanManageStays();

        PageRequest page = TableQuery.Read(Request);
        if (page.Sort is null)
        {
            // Newest bookings first until a column is chosen.
            page = new PageRequest(page.Page, page.Size, nameof(BookingRow.Id), descending: true);
        }

        if (From is DateTime from && To is DateTime to && to.Date < from.Date)
        {
            ModelState.AddModelError(nameof(To), "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
            return Page();
        }

        Bookings = _stays.Search(actor, new BookingFilter(From, To, Status, Customer), page);
        Today = _clock.Now.Date;
        QuickViews = BuildQuickViews(Today);
        if (offeredRoom is int room)
        {
            OfferRoom(room);
        }

        return TableQuery.PastLastPage(Request, Bookings) ?? Page();
    }

    // The booking modal as the room map's free cell asks for it: that room, tonight; the guest is still to be found.
    // The room was free when the map was drawn; if it has been booked since, it is not in the list and the modal
    // asks for a room like any other refused choice. StayService.Book checks again.
    private void OfferRoom(int roomId)
    {
        DateTime tomorrow = Today.AddDays(1);
        FreeRooms = RoomChoices(Today, tomorrow);
        Input = new BookingInput
        {
            RoomId = FreeRooms.Any(room => room.Id == roomId) ? roomId : null,
            CheckInDate = Today,
            CheckOutDate = tomorrow,
        };
        OpenBooking = true;
    }

    // "Cần nhận phòng hôm nay": booked stays that include today, so a guest due yesterday who has not come yet is
    // listed too. "Đang ở": every guest in the house, the earliest check-out day first, so the overdue guests and
    // those leaving today are on top. A view is shown as chosen when the filters are exactly its own.
    private List<QuickView> BuildQuickViews(DateTime today)
    {
        string day = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return
        [
            new QuickView(
                "Tất cả", [], Status is null && From is null && To is null && string.IsNullOrEmpty(Customer)),
            new QuickView(
                "Cần nhận phòng hôm nay",
                new Dictionary<string, string> { ["status"] = nameof(BookingStatus.Reserved), ["from"] = day, ["to"] = day },
                Status == BookingStatus.Reserved && From == today && To == today && string.IsNullOrEmpty(Customer)),
            new QuickView(
                "Đang ở",
                new Dictionary<string, string>
                {
                    ["status"] = nameof(BookingStatus.CheckedIn),
                    [TableQuery.SortKey] = nameof(BookingRow.CheckOutDate),
                },
                Status == BookingStatus.CheckedIn && From is null && To is null && string.IsNullOrEmpty(Customer)),
        ];
    }

    // After a refused POST the page is shown again, so the grid is loaded again. That load is refused too when the
    // employee may not open the page (a request sent by hand): then go home.
    private IActionResult ShowPageAfterRefusal()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>A quick view above the grid: its caption, the filters of its link, and whether it is on screen now.</summary>
    public sealed record QuickView(string Label, Dictionary<string, string> Query, bool Active);

    /// <summary>A free room in the modal: the option text and the line shown when it is chosen.</summary>
    public sealed record RoomChoice(int Id, string Label, string Summary);

    /// <summary>Booking form fields (BM5).</summary>
    public sealed class BookingInput
    {
        /// <summary>Text typed to find the guest.</summary>
        public string? CustomerKeyword { get; set; }

        /// <summary>Guest chosen among the suggestions; required to book.</summary>
        public int? CustomerId { get; set; }

        /// <summary>Text of the chosen suggestion, only to show it again; booking uses the Id.</summary>
        public string? CustomerLabel { get; set; }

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
        /// <summary>Number of entries shown for this booking when the page loaded.</summary>
        public int? ExpectedUsageCount { get; set; }

        /// <summary>Service chosen in the list.</summary>
        [Required(ErrorMessage = "Chọn dịch vụ.")]
        public int? ServiceId { get; set; }

        /// <summary>Units used.</summary>
        [Required(ErrorMessage = "Nhập số lượng.")]
        [Range(1, 1000, ErrorMessage = "Số lượng phải từ 1 đến 1.000.")]
        public int? Quantity { get; set; }
    }
}
