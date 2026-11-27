using HotelCRM.Business.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Hotel.Queries;
using HotelCRM.Domain.Paging;
using HotelCRM.GUI.Demo;
using HotelCRM.GUI.Inputs;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// frm203 "Đặt phòng & lưu trú" (F6, UC08, BM5): booking list with check-in, check-out (L3) and cancel on
/// each row, and a booking form in a modal. Every action goes through <see cref="StayService"/>; the page
/// only turns the result or the Domain's message into a toast.
/// </summary>
public sealed class frm203_nv_stayModel : PageModel
{
    private readonly StayService _stays;

    /// <summary>The service comes from Program.cs (Composition Root).</summary>
    public frm203_nv_stayModel(StayService stays)
    {
        _stays = stays;
    }

    /// <summary>Filter: part of the booking code, customer name or room number.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    /// <summary>Filter: one status, or all.</summary>
    [BindProperty(SupportsGet = true)]
    public BookingStatus? Status { get; set; }

    /// <summary>Page number ("p": Razor Pages keeps "page" for the page name).</summary>
    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;

    /// <summary>Sort key; the query ignores keys it does not allow.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; }

    /// <summary>Sort from high to low.</summary>
    [BindProperty(SupportsGet = true)]
    public bool Desc { get; set; }

    /// <summary>Fields of the booking form.</summary>
    [BindProperty]
    public BookingInput Input { get; set; } = new();

    /// <summary>Booking list.</summary>
    public PagedResult<StayListRow> List { get; private set; } = null!;

    /// <summary>Rooms of the booking form.</summary>
    public IReadOnlyList<RoomOption> Rooms { get; private set; } = [];

    /// <summary>Customers of the booking form.</summary>
    public IReadOnlyList<CustomerOption> Customers { get; private set; } = [];

    /// <summary>Opens the booking modal on load: the form came back with errors.</summary>
    public bool OpenBookingForm { get; private set; }

    /// <summary>Shows the list; the booking form starts with tonight's stay.</summary>
    public void OnGet()
    {
        Load();
        Input.CheckInDate = DateTime.Today;
        Input.CheckOutDate = DateTime.Today.AddDays(1);
    }

    /// <summary>
    /// Books a room. Invalid fields or a Domain refusal (dates, room taken) show the form again with the message;
    /// success redirects to the list with a toast (Post/Redirect/Get, so F5 does not book twice).
    /// </summary>
    public IActionResult OnPostBook()
    {
        if (ModelState.IsValid)
        {
            try
            {
                Booking booking = _stays.Book(Input.CustomerId!.Value, Input.RoomId!.Value, Input.CheckInDate!.Value,
                    Input.CheckOutDate!.Value, SampleHotelData.DemoEmployeeId, DateTime.Now);
                string room = _stays.GetRoomOptions().First(r => r.RoomId == booking.RoomId).RoomNumber;
                TempData[ToastKeys.Success] = $"Đã đặt {Fmt.BookingCode(booking.Id)} · phòng {room} · "
                    + $"{booking.Nights} đêm · {Fmt.Money(booking.TotalAmount)} đ.";
                return RedirectToPage();
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        Load();
        OpenBookingForm = true;
        return Page();
    }

    /// <summary>Check-in of a reserved booking.</summary>
    public IActionResult OnPostCheckIn(int bookingId)
    {
        return Run(() =>
        {
            _stays.CheckIn(bookingId, DateTime.Now);
            return $"Đã nhận phòng {Fmt.BookingCode(bookingId)}.";
        });
    }

    /// <summary>Check-out (L3): the customer earns the points of the stay.</summary>
    public IActionResult OnPostCheckOut(int bookingId)
    {
        return Run(() =>
        {
            int points = _stays.CheckOut(bookingId, DateTime.Now);
            return $"Đã trả phòng {Fmt.BookingCode(bookingId)} · khách được cộng {Fmt.Number(points)} điểm.";
        });
    }

    /// <summary>Cancels a reserved booking.</summary>
    public IActionResult OnPostCancel(int bookingId)
    {
        return Run(() =>
        {
            _stays.Cancel(bookingId);
            return $"Đã hủy đặt phòng {Fmt.BookingCode(bookingId)}.";
        });
    }

    /// <summary>
    /// Runs a row action and returns to the same list (filters kept). A rule the Domain refuses becomes an error
    /// toast instead of an error page. To be replaced by TV1's <c>ErrorHandler.Run</c> once it exists.
    /// </summary>
    private IActionResult Run(Func<string> action)
    {
        try
        {
            TempData[ToastKeys.Success] = action();
        }
        catch (DomainException ex)
        {
            TempData[ToastKeys.Error] = ex.Message;
        }

        return Redirect(QueryLinks.With(Request, ("handler", null)));
    }

    /// <summary>Address of a row action: the current list URL (filters, sort, page) plus the handler name.</summary>
    public string ActionUrl(string handler)
    {
        return QueryLinks.With(Request, ("handler", handler));
    }

    private void Load()
    {
        List = _stays.Search(new StaySearch(Q, Status), new PageRequest(PageNumber, sort: Sort, descending: Desc));
        Rooms = _stays.GetRoomOptions();
        Customers = _stays.GetCustomerOptions();
    }
}
