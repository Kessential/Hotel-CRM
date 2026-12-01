using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// The general error page. UseExceptionHandler("/Error") runs it again inside the failed request, so it
/// logs that exception and shows one fixed sentence; the exception itself never reaches the page.
/// </summary>
// Not cached, so a later visit never shows an old error. Antiforgery is skipped because a failed POST
// is replayed here as a POST without a token, which would otherwise end in 400 instead of this page.
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public sealed class ErrorModel : PageModel
{
    /// <summary>
    /// Logs the exception of the failed request, if any, and shows the page. Not wrapped in
    /// ErrorHandler.Run: this page is where ErrorHandler sends errors, so it must not send them back.
    /// </summary>
    public IActionResult OnGet()
    {
        // Null when someone opens /Error directly: there is nothing to log.
        Exception? exception = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (exception is not null)
        {
            ErrorHandler.Log(exception);
        }

        return Page();
    }

    /// <summary>
    /// Same as <see cref="OnGet"/> for a failed POST: UseExceptionHandler replays the request with its own
    /// method, and without this handler the page would render without logging the exception.
    /// </summary>
    public IActionResult OnPost()
    {
        return OnGet();
    }
}
