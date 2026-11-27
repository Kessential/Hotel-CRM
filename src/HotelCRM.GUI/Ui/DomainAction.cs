using HotelCRM.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Runs a button action of a page and returns to the same list (filters, tab and page kept): the action's
/// message becomes a success toast, a rule the Domain refuses becomes an error toast instead of an error page.
/// To be folded into TV1's <c>ErrorHandler.Run</c> (logging, unexpected errors) once it exists.
/// </summary>
public static class DomainAction
{
    /// <summary>Runs <paramref name="action"/>, writes its message or the Domain's refusal to TempData, redirects back.</summary>
    public static IActionResult Run(PageModel page, Func<string> action)
    {
        try
        {
            page.TempData[ToastKeys.Success] = action();
        }
        catch (DomainException ex)
        {
            page.TempData[ToastKeys.Error] = ex.Message;
        }

        return new RedirectResult(QueryLinks.With(page.Request, ("handler", null)));
    }
}
