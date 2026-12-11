using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F6.1 / UC08 (extension): room types → rooms, Master-Detail (09-giao-dien.md 4.4). Without <c>?id=</c> the page
/// lists the room types; with it, it shows one type and its rooms. The administrator adds and edits; the other
/// roles read, with the buttons locked and a line saying why.
/// </summary>
/// <remarks>
/// The page has two forms (room type, room). Each handler binds only its own form as a handler parameter with its
/// own prefix, so the required fields of the form that was not sent are not checked.
/// </remarks>
public sealed class frm202_dm_roomModel : PageModel
{
    /// <summary>Line under the page header when the buttons are locked.</summary>
    public const string LockedReason = "Chỉ Admin thêm, sửa loại phòng và phòng.";

    private readonly StayService _stays;
    private readonly IClock _clock;

    /// <summary>Creates the page with the request's StayService and the app clock.</summary>
    public frm202_dm_roomModel(StayService stays, IClock clock)
    {
        _stays = stays;
        _clock = clock;
    }

    /// <summary>The day of the room map, from the clock: decides "Quá hạn trả" and which guests can come in.</summary>
    public DateTime Today { get; private set; }

    /// <summary>
    /// Whether a room cell checks the guest in or out (Admin, Manager, Receptionist). Asked from the employee's own
    /// permission (Q6); only the second barrier, StayService checks again. Others get the read-only room info.
    /// </summary>
    public bool CanStay { get; private set; }

    /// <summary>Field of the check-in and check-out modals opened from a room cell.</summary>
    public RowInput RowForm { get; set; } = new();

    /// <summary>Every room type with its rooms: the Master table.</summary>
    public IReadOnlyList<RoomType> RoomTypes { get; private set; } = [];

    /// <summary>Every room by floor with its state today: the "Sơ đồ phòng" tab; empty on the detail page.</summary>
    public IReadOnlyList<RoomMapRow> RoomMap { get; private set; } = [];

    /// <summary>The type shown on the detail page (<c>?id=</c>), or null on the list.</summary>
    public RoomType? Detail { get; private set; }

    /// <summary>
    /// Whether the add and edit buttons are enabled: asked from the employee's own permission (Q6). Only the second
    /// barrier; StayService checks again.
    /// </summary>
    public bool CanManage { get; private set; }

    /// <summary>Fields of the add/edit room type modal.</summary>
    public RoomTypeInput RoomTypeForm { get; set; } = new();

    /// <summary>Fields of the add/edit room modal.</summary>
    public RoomInput RoomForm { get; set; } = new();

    /// <summary>
    /// The list (<paramref name="id"/> null) or the rooms of one type. An <c>?id=</c> no type has (a hand-edited
    /// address; types are never deleted) shows the list. A database error goes back to the home page.
    /// </summary>
    public IActionResult OnGet(int? id)
    {
        return ErrorHandler.Run(this, () => ShowPage(id), () => RedirectToPage("/frm001_main"));
    }

    /// <summary>
    /// "Thêm loại phòng" or "Sửa" on a row of the list → <see cref="StayService.SaveRoomType"/>; back to the list.
    /// </summary>
    public IActionResult OnPostSaveRoomType([Bind(Prefix = nameof(RoomTypeForm))] RoomTypeInput roomTypeForm)
    {
        RoomTypeForm = roomTypeForm;
        return ErrorHandler.Run(this, () =>
        {
            if (!ModelState.IsValid)
            {
                return ShowPage(null);
            }

            _stays.SaveRoomType(
                HttpContext.GetActor(),
                roomTypeForm.Id,
                roomTypeForm.Name!,
                roomTypeForm.PricePerNight!.Value,
                roomTypeForm.Capacity!.Value);
            TempData[ToastKeys.Success] = roomTypeForm.Id is null
                ? $"Đã thêm loại phòng {roomTypeForm.Name!.Trim()}."
                : $"Đã lưu loại phòng {roomTypeForm.Name!.Trim()}.";
            return RedirectToPage("/frm202_dm_room", new { id = (int?)null });
        }, () => ShowPageAfterRefusal(null));
    }

    /// <summary>
    /// "Thêm phòng" or "Sửa" on a row of the detail page → <see cref="StayService.SaveRoom"/> in the type
    /// <paramref name="id"/>; back to that type.
    /// </summary>
    public IActionResult OnPostSaveRoom(int id, [Bind(Prefix = nameof(RoomForm))] RoomInput roomForm)
    {
        RoomForm = roomForm;
        return ErrorHandler.Run(this, () =>
        {
            if (!ModelState.IsValid)
            {
                return ShowPage(id);
            }

            _stays.SaveRoom(HttpContext.GetActor(), roomForm.Id, id, roomForm.Number!, roomForm.Floor!.Value);
            TempData[ToastKeys.Success] = roomForm.Id is null
                ? $"Đã thêm phòng {roomForm.Number!.Trim()}."
                : $"Đã lưu phòng {roomForm.Number!.Trim()}.";
            return RedirectToPage("/frm202_dm_room", new { id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>
    /// A room cell → <see cref="StayService.CheckIn"/> for the guest due in; back to the map with a toast.
    /// </summary>
    public IActionResult OnPostCheckIn([Bind(Prefix = nameof(RowForm))] RowInput rowForm)
    {
        return RunStayAction(rowForm, bookingId =>
        {
            _stays.CheckIn(HttpContext.GetActor(), bookingId);
            return $"Đã nhận phòng cho đặt phòng {bookingId}.";
        });
    }

    /// <summary>
    /// A room cell → <see cref="StayService.CheckOut"/> (flow L3) for the guest in the room; back to the map with a
    /// toast, as on frm203.
    /// </summary>
    public IActionResult OnPostCheckOut([Bind(Prefix = nameof(RowForm))] RowInput rowForm)
    {
        return RunStayAction(rowForm, bookingId =>
        {
            CheckOutResult result = _stays.CheckOut(HttpContext.GetActor(), bookingId);
            string upgrade = result.Upgraded ? $" Khách lên hạng {result.TierName}." : "";
            return $"Đã trả phòng, cộng {Fmt.Number(result.Points)} điểm.{upgrade}";
        });
    }

    /// <summary>
    /// Badge of a room cell: the state of the room, or "Quá hạn" in red when the guest is past the check-out day
    /// (<see cref="RoomMapRow.IsOverdue"/>), so the overdue rooms stand out of the occupied ones.
    /// </summary>
    public static StatusBadge CellBadge(RoomMapRow room, DateTime today)
    {
        return room.IsOverdue(today) ? OverdueBadge : StateBadge(room.State);
    }

    /// <summary>
    /// Badge of a guest past the check-out day, on the room map and the booking grid of frm203. "Quá hạn" alone fits
    /// one line of a room cell; the cell's "trả dd/MM" and the grid's "Ngày trả" column say what is overdue.
    /// </summary>
    public static readonly StatusBadge OverdueBadge = new("Quá hạn", Tone.Danger);

    /// <summary>
    /// The legend of the map: every cell badge with its count, also when the count is 0. An overdue room is counted
    /// once, under "Quá hạn", so the counts add up to the rooms.
    /// </summary>
    public IReadOnlyList<(StatusBadge Badge, int Count)> Legend()
    {
        StatusBadge[] badges =
        [
            StateBadge(RoomState.Free),
            StateBadge(RoomState.Occupied),
            OverdueBadge,
            StateBadge(RoomState.Reserved),
        ];
        return badges.Select(badge => (badge, RoomMap.Count(room => CellBadge(room, Today) == badge))).ToList();
    }

    /// <summary>
    /// Whether a room cell links to the booking modal of frm203 with the room chosen: a free room, for an employee who
    /// handles stays. Free today means no booking holds the room tonight, so tonight is offered first.
    /// </summary>
    public bool CanBook(RoomMapRow room)
    {
        return CanStay && room.State == RoomState.Free;
    }

    /// <summary>
    /// The modal a room cell opens: check-out for a guest in the room, check-in for a guest whose day has come, the
    /// read-only room info otherwise or for an employee who may not handle stays. A cell that books (<see cref="CanBook"/>)
    /// is a link instead.
    /// </summary>
    public string CellTarget(RoomMapRow room)
    {
        if (CanStay && room.State == RoomState.Occupied)
        {
            return "#m-checkout";
        }

        return CanStay && room.IsArrivalDue(Today) ? "#m-checkin" : "#m-room-info";
    }

    /// <summary>
    /// Title of the modal a room cell opens: the question with the room, the guest and the dates for an action, the
    /// room number for the info.
    /// </summary>
    public string CellTitle(RoomMapRow room)
    {
        string dates = room.CheckInDate is { } from && room.CheckOutDate is { } to
            ? $" ({from.ToString("dd/MM", CultureInfo.InvariantCulture)} → {to.ToString("dd/MM", CultureInfo.InvariantCulture)})"
            : "";
        return CellTarget(room) switch
        {
            "#m-checkout" => $"Trả phòng {room.Number} · {room.CustomerName}{dates}?",
            "#m-checkin" => $"Nhận phòng {room.Number} · {room.CustomerName}{dates}?",
            _ => $"Phòng {room.Number}",
        };
    }

    /// <summary>Values a room cell puts in its modal: the booking for an action, the room info otherwise.</summary>
    public string CellValues(RoomMapRow room)
    {
        return CellTarget(room) == "#m-room-info"
            ? RoomInfoValues(room)
            : JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["RowForm.BookingId"] = room.BookingId!.Value.ToString(CultureInfo.InvariantCulture),
            });
    }

    /// <summary>Badge of a room state; the same tones as the booking badges of frm203.</summary>
    public static StatusBadge StateBadge(RoomState state)
    {
        return state switch
        {
            RoomState.Occupied => new StatusBadge("Đang ở", Tone.Warning),
            RoomState.Reserved => new StatusBadge("Đã đặt", Tone.Info),
            _ => new StatusBadge("Trống", Tone.Success),
        };
    }

    /// <summary>
    /// Last line of a room cell, so the desk sees the dates without opening it: "trả dd/MM" for a guest in the
    /// room, "đến dd/MM" for a coming guest; empty for a free room. The year is left out; the modal has it.
    /// </summary>
    public static string ShortDate(RoomMapRow room)
    {
        return room.State switch
        {
            RoomState.Occupied => "trả " + room.CheckOutDate!.Value.ToString("dd/MM", CultureInfo.InvariantCulture),
            RoomState.Reserved => "đến " + room.CheckInDate!.Value.ToString("dd/MM", CultureInfo.InvariantCulture),
            _ => string.Empty,
        };
    }

    /// <summary>
    /// Values a room cell puts in the room info modal (form.js fills the elements marked <c>data-hc-field</c>): the
    /// guest and the dates of the deciding booking, "—" when the room is free.
    /// </summary>
    public static string RoomInfoValues(RoomMapRow room)
    {
        bool occupied = room.State == RoomState.Occupied;
        bool free = room.State == RoomState.Free;
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["Type"] = room.RoomTypeName,
            ["State"] = StateBadge(room.State).Text,
            ["Guest"] = room.CustomerName ?? "—",
            ["FromLabel"] = occupied ? "Nhận phòng" : "Ngày đến",
            ["From"] = free ? "—" : Fmt.Date(room.CheckInDate!.Value),
            ["ToLabel"] = occupied ? "Trả phòng (dự kiến)" : "Ngày đi",
            ["To"] = free ? "—" : Fmt.Date(room.CheckOutDate!.Value),
        });
    }

    /// <summary>Values the "Sửa" button of a room type puts in its modal (form.js).</summary>
    public static string RoomTypeValues(RoomType type)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["RoomTypeForm.Id"] = type.Id.ToString(CultureInfo.InvariantCulture),
            ["RoomTypeForm.Name"] = type.Name,
            // A number field takes plain digits, no thousands separators.
            ["RoomTypeForm.PricePerNight"] = type.PricePerNight.ToString("0", CultureInfo.InvariantCulture),
            ["RoomTypeForm.Capacity"] = type.Capacity.ToString(CultureInfo.InvariantCulture),
        });
    }

    /// <summary>Values the "Sửa" button of a room puts in its modal.</summary>
    public static string RoomValues(Room room)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["RoomForm.Id"] = room.Id.ToString(CultureInfo.InvariantCulture),
            ["RoomForm.Number"] = room.Number,
            ["RoomForm.Floor"] = room.Floor.ToString(CultureInfo.InvariantCulture),
        });
    }

    private IActionResult ShowPage(int? id)
    {
        Employee actor = HttpContext.GetActor();
        RoomTypes = _stays.GetRoomTypes();
        Detail = RoomTypes.FirstOrDefault(type => type.Id == id);
        if (id is not null && Detail is null)
        {
            return RedirectToPage("/frm202_dm_room", new { id = (int?)null });
        }

        CanManage = actor.CanManageCatalogs();
        CanStay = actor.CanManageStays();
        Today = _clock.Now.Date;
        if (Detail is null)
        {
            RoomMap = _stays.GetRoomMap();
        }

        return Page();
    }

    // Check-in or check-out from a room cell; any outcome goes back to the map, where the toast tells it. A refusal
    // (the guest was checked out at the desk meanwhile) shows the map again with the error toast.
    private IActionResult RunStayAction(RowInput rowForm, Func<int, string> action)
    {
        RowForm = rowForm;
        return ErrorHandler.Run(this, () =>
        {
            if (rowForm.BookingId is not int bookingId)
            {
                TempData[ToastKeys.Error] = "Yêu cầu thiếu mã đặt phòng.";
                return RedirectToPage("/frm202_dm_room", new { id = (int?)null });
            }

            TempData[ToastKeys.Success] = action(bookingId);
            return RedirectToPage("/frm202_dm_room", new { id = (int?)null });
        }, () => ShowPageAfterRefusal(null));
    }

    // After a refused POST the modal opens again over the page, so the page's data is loaded again. If that load
    // fails too (the database is gone), go home.
    private IActionResult ShowPageAfterRefusal(int? id)
    {
        return ErrorHandler.Run(this, () => ShowPage(id), () => RedirectToPage("/frm001_main"));
    }

    /// <summary>Room type form fields (InputModel of the GUI, not the RoomType entity).</summary>
    public sealed class RoomTypeInput
    {
        /// <summary>Null when adding; the type being edited otherwise.</summary>
        public int? Id { get; set; }

        /// <summary>Name of the type.</summary>
        [Required(ErrorMessage = "Nhập tên loại phòng.")]
        public string? Name { get; set; }

        /// <summary>Price of one night in whole VND.</summary>
        [Required(ErrorMessage = "Nhập giá mỗi đêm.")]
        [Range(1, int.MaxValue, ErrorMessage = "Giá mỗi đêm phải lớn hơn 0.")]
        public int? PricePerNight { get; set; }

        /// <summary>Guests a room of this type sleeps.</summary>
        [Required(ErrorMessage = "Nhập sức chứa.")]
        [Range(1, int.MaxValue, ErrorMessage = "Sức chứa phải lớn hơn 0.")]
        public int? Capacity { get; set; }
    }

    /// <summary>Form of the check-in and check-out modals of a room cell.</summary>
    public sealed class RowInput
    {
        /// <summary>The booking that decides the room's state.</summary>
        public int? BookingId { get; set; }
    }

    /// <summary>Room form fields (InputModel of the GUI, not the Room entity). The type is the page's <c>?id=</c>.</summary>
    public sealed class RoomInput
    {
        /// <summary>Null when adding; the room being edited otherwise.</summary>
        public int? Id { get; set; }

        /// <summary>Room number, e.g. "305".</summary>
        [Required(ErrorMessage = "Nhập số phòng.")]
        public string? Number { get; set; }

        /// <summary>Floor of the room.</summary>
        [Required(ErrorMessage = "Nhập tầng.")]
        [Range(1, int.MaxValue, ErrorMessage = "Tầng phải lớn hơn 0.")]
        public int? Floor { get; set; }
    }
}
