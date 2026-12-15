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
/// F6.3 / UC08 (extension): the hotel service catalogue (laundry, spa, breakfast, pick-up), one table without a
/// detail page (09-giao-dien.md 4.4). The administrator adds and edits; the other roles read, with the buttons locked
/// and a line saying why. A service is never deleted: it is taken out of use by clearing "Còn cung cấp", so the usages
/// already recorded keep their service.
/// </summary>
public sealed class frm208_dm_serviceModel : PageModel
{
    /// <summary>Line under the page header when the buttons are locked.</summary>
    public const string LockedReason = "Chỉ Admin thêm, sửa danh mục dịch vụ.";

    private readonly HotelServiceService _services;

    /// <summary>Creates the page with the request's HotelServiceService.</summary>
    public frm208_dm_serviceModel(HotelServiceService services)
    {
        _services = services;
    }

    /// <summary>Every service, inactive ones too, in the order they were added.</summary>
    public IReadOnlyList<HotelService> Services { get; private set; } = [];

    /// <summary>
    /// Whether the add and edit buttons are enabled: asked from the employee's own permission (Q6). Only the second
    /// barrier; HotelServiceService checks again.
    /// </summary>
    public bool CanManage { get; private set; }

    /// <summary>Fields of the add/edit modal.</summary>
    [BindProperty]
    public ServiceInput Input { get; set; } = new();

    /// <summary>The catalogue. A database error goes back to the home page with the toast.</summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>"Thêm dịch vụ" or "Sửa" on a row → <see cref="HotelServiceService.SaveService"/>.</summary>
    public IActionResult OnPostSave()
    {
        return ErrorHandler.Run(this, () =>
        {
            if (!ModelState.IsValid)
            {
                return ShowPage();
            }

            _services.SaveService(
                HttpContext.GetActor(),
                Input.Id,
                Input.Name!,
                Input.Category!,
                Input.Price!.Value,
                Input.IsActive);
            TempData[ToastKeys.Success] = Input.Id is null
                ? $"Đã thêm dịch vụ {Input.Name!.Trim()}."
                : $"Đã lưu dịch vụ {Input.Name!.Trim()}.";
            return RedirectToPage("/frm208_dm_service");
        }, ShowPageAfterRefusal);
    }

    /// <summary>
    /// Badge of the "Trạng thái" column, only for a service no longer offered: most services are offered, and a
    /// green badge on every row would hide the few that are not. Null for an offered service.
    /// </summary>
    public static StatusBadge? ActiveBadge(HotelService service)
    {
        return service.IsActive ? null : new StatusBadge("Ngừng cung cấp", Tone.Neutral);
    }

    /// <summary>Values "Thêm dịch vụ" puts in the empty modal: the service is offered.</summary>
    public static string NewValues()
    {
        return JsonSerializer.Serialize(new Dictionary<string, string> { ["Input.IsActive"] = "true" });
    }

    /// <summary>Values the "Sửa" button of a row puts in the modal (form.js).</summary>
    public static string EditValues(HotelService service)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["Input.Id"] = service.Id.ToString(CultureInfo.InvariantCulture),
            ["Input.Name"] = service.Name,
            ["Input.Category"] = service.Category,
            // A number field takes plain digits, no thousands separators.
            ["Input.Price"] = service.Price.ToString("0", CultureInfo.InvariantCulture),
            ["Input.IsActive"] = service.IsActive ? "true" : "false",
        });
    }

    private IActionResult ShowPage()
    {
        Employee actor = HttpContext.GetActor();
        Services = _services.GetCatalog();
        CanManage = actor.CanManageCatalogs();
        return Page();
    }

    // After a refused POST the modal opens again over the page, so the catalogue is loaded again. If that load fails
    // too (the database is gone), go home.
    private IActionResult ShowPageAfterRefusal()
    {
        return ErrorHandler.Run(this, ShowPage, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>Service form fields (InputModel of the GUI, not the HotelService entity).</summary>
    public sealed class ServiceInput
    {
        /// <summary>Null when adding; the service being edited otherwise.</summary>
        public int? Id { get; set; }

        /// <summary>Name of the service.</summary>
        [Required(ErrorMessage = "Nhập tên dịch vụ.")]
        public string? Name { get; set; }

        /// <summary>Group the service is listed under.</summary>
        [Required(ErrorMessage = "Nhập nhóm dịch vụ.")]
        public string? Category { get; set; }

        /// <summary>Price of one unit in whole VND.</summary>
        [Required(ErrorMessage = "Nhập giá dịch vụ.")]
        [Range(1, int.MaxValue, ErrorMessage = "Giá dịch vụ phải lớn hơn 0.")]
        public int? Price { get; set; }

        /// <summary>Whether the hotel still offers the service.</summary>
        public bool IsActive { get; set; }
    }
}
