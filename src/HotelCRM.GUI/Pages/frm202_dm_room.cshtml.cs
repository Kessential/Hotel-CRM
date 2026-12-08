using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Hotel;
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

    /// <summary>Creates the page with the request's StayService.</summary>
    public frm202_dm_roomModel(StayService stays)
    {
        _stays = stays;
    }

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
        if (Detail is null)
        {
            RoomMap = _stays.GetRoomMap();
        }

        return Page();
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
