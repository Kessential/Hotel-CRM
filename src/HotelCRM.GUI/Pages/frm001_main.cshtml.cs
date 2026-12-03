using System.Globalization;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// Home page (09-giao-dien.md 2.2). It only puts the blocks of the two subsystems together; for now it
/// has the greeting line. The customer care numbers (TV1) and the customer blocks (TV2) come in P3.
/// </summary>
public sealed class frm001_mainModel : PageModel
{
    private readonly IClock _clock;

    /// <summary>Creates the page with the app clock, the only source of "now".</summary>
    public frm001_mainModel(IClock clock)
    {
        _clock = clock;
    }

    /// <summary>"Chào buổi sáng, Nguyễn Văn A": the part of the day by the clock, then the full name.</summary>
    public string Greeting { get; private set; } = "";

    /// <summary>Today and the role, e.g. "30/11/2026 · vai trò Quản lý".</summary>
    public string DateAndRole { get; private set; } = "";

    /// <summary>
    /// Builds the greeting for the logged-in employee. Nothing here calls a service yet (the customer care
    /// figures come in P3); the handler still runs through ErrorHandler.Run like every page handler. The home
    /// page has no parent page, so a refusal shows the page itself with the toast.
    /// </summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, BuildGreeting);
    }

    private IActionResult BuildGreeting()
    {
        Employee actor = HttpContext.GetActor();
        DateTime now = _clock.Now;
        Greeting = $"Chào buổi {PartOfDay(now.Hour)}, {actor.FullName}";
        // Invariant culture: "/" in a format is the culture's date separator, "." on some machines.
        DateAndRole = $"{now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)} · vai trò {RoleNames.Of(actor.Role)}";
        return Page();
    }

    // Morning until 11:59, afternoon until 17:59, evening after that.
    private static string PartOfDay(int hour) => hour switch
    {
        < 12 => "sáng",
        < 18 => "chiều",
        _ => "tối",
    };
}
