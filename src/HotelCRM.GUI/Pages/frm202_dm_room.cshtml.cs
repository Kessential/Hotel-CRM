using HotelCRM.Business.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Hotel.Queries;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// frm202 "Loại phòng & phòng" (F6.1, UC08). Master-Detail: without <c>id</c> the room types with their counts;
/// with <c>id</c> one type, its summary strip and one tab: its rooms today, or its coming stays.
/// </summary>
[RequestFormLimits(MultipartBodyLengthLimit = 2 * UploadedImageStore.MaxBytes)]
public sealed class frm202_dm_roomModel : PageModel
{
    /// <summary>Tab keys in the URL (?tab=).</summary>
    public const string RoomsTab = "rooms";
    public const string ScheduleTab = "lich";

    private readonly StayService _stays;
    private readonly UploadedImageStore _images;

    /// <summary>The service and the picture store come from Program.cs (Composition Root).</summary>
    public frm202_dm_roomModel(StayService stays, UploadedImageStore images)
    {
        _stays = stays;
        _images = images;
    }

    /// <summary>New picture of the room type chosen in the form.</summary>
    [BindProperty]
    public IFormFile? Image { get; set; }

    /// <summary>Go back to the default icon (ignored when a new picture is chosen).</summary>
    [BindProperty]
    public bool RemoveImage { get; set; }

    /// <summary>Opens the picture form on load: it came back with an error.</summary>
    public bool OpenImageForm { get; private set; }

    /// <summary>Room type to show; null shows the list of types.</summary>
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    /// <summary>Open tab of the detail view.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Tab { get; set; }

    /// <summary>Every room type (both views: the list, and the header of the detail).</summary>
    public IReadOnlyList<RoomTypeRow> Types { get; private set; } = [];

    /// <summary>Type of the detail view; null with an Id means it was not found.</summary>
    public RoomTypeRow? Type { get; private set; }

    /// <summary>Rows of the "Phòng" tab.</summary>
    public IReadOnlyList<RoomRow> Rooms { get; private set; } = [];

    /// <summary>Rows of the "Lịch đặt sắp tới" tab.</summary>
    public IReadOnlyList<StayListRow> Upcoming { get; private set; } = [];

    /// <summary>Reads the types, then the open tab of the chosen type.</summary>
    public void OnGet()
    {
        Types = _stays.GetRoomTypes();
        if (Id is not int id)
        {
            return;
        }

        Type = Types.FirstOrDefault(t => t.RoomTypeId == id);
        if (Type is null)
        {
            return;
        }

        // Until IClock exists the page uses the machine's date.
        if (Tab == ScheduleTab)
        {
            Upcoming = _stays.GetUpcomingStays(id, DateTime.Today);
        }
        else
        {
            Tab = RoomsTab;
            Rooms = _stays.GetRooms(id, DateTime.Today);
        }
    }

    /// <summary>
    /// Changes or removes the picture of the room type being viewed. A new file is checked and saved first; if the
    /// Domain refuses, that file is deleted. A replaced uploaded picture is deleted from disk.
    /// </summary>
    public IActionResult OnPostImage()
    {
        string? saved = null;
        if (Image is not null && !_images.TrySave(Image, UploadedImageStore.RoomTypes, out saved, out string imageError))
        {
            ModelState.AddModelError(nameof(Image), imageError);
        }
        else if (Image is null && !RemoveImage)
        {
            ModelState.AddModelError(nameof(Image), "Chọn ảnh mới, hoặc đánh dấu \"Bỏ ảnh\".");
        }
        else
        {
            try
            {
                _images.DeleteIfUploaded(_stays.ChangeRoomTypeImage(Id ?? 0, saved));
                TempData[ToastKeys.Success] = saved is null ? "Đã bỏ ảnh loại phòng." : "Đã đổi ảnh loại phòng.";
                return RedirectToPage(new { id = Id });
            }
            catch (DomainException ex)
            {
                _images.DeleteIfUploaded(saved);
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        OnGet();
        OpenImageForm = true;
        return Page();
    }
}
