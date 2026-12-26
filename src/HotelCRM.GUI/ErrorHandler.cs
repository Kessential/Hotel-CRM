using System.Security.Claims;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI;

/// <summary>
/// The one place in the GUI that deals with exceptions (04-quy-tac.md 2.2). Every page handler runs through
/// <see cref="Run"/>, so a refusal from the Domain becomes an error toast and pages never write try/catch.
/// Unexpected and database errors go to <c>logs/error.log</c> next to the program, so the page never shows
/// a stack trace.
/// </summary>
public static class ErrorHandler
{
    // 04-quy-tac.md 2.1: a database error shows this fixed sentence, never the SQLite message.
    private const string DataAccessMessage =
        "Không ghi được dữ liệu. Vui lòng thử lại; nếu lỗi lặp lại, báo quản trị hệ thống.";

    private static readonly string LogPath = Path.Combine(AppContext.BaseDirectory, "logs", "error.log");

    // Requests run in parallel; the lock keeps two entries from being written into each other.
    private static readonly Lock LogLock = new();

    // ErrorHandler is static, so it cannot receive IClock by constructor; it still reads the time
    // through SystemClock, the only class that calls DateTime.Now.
    private static readonly IClock Clock = new SystemClock();

    /// <summary>
    /// Runs a page handler (OnGet…, OnPost…) and turns a refusal into an error toast
    /// (<see cref="ToastKeys.Error"/>), then returns <paramref name="onRefused"/>:
    /// <list type="bullet">
    /// <item><see cref="DomainException"/> (validation, business rule, authorization): its Vietnamese message.
    /// An <see cref="AuthorizationException"/> is also logged as a warning, since the button was hidden and
    /// someone sent the request by hand.</item>
    /// <item><see cref="DataAccessException"/>: the fixed sentence of 04-quy-tac.md 2.1; the original error is
    /// logged.</item>
    /// </list>
    /// Any other exception is a programming error and is not caught: UseExceptionHandler("/Error") in
    /// Program.cs sends it to the error page, which logs it (status 500).
    /// </summary>
    /// <param name="page">The page whose handler runs; its TempData receives the toast.</param>
    /// <param name="handler">The handler's work, returning the normal result.</param>
    /// <param name="onRefused">
    /// What to show after a refusal. OnGet…: always pass a redirect to the parent page, because the page's own
    /// data is missing; TempData survives one redirect, so the toast shows there. OnPost…: reload the page's
    /// data, then <c>Page()</c> so the typed fields stay. Null means <c>page.Page()</c>, for a page with no
    /// data to load.
    /// </param>
    public static IActionResult Run(PageModel page, Func<IActionResult> handler, Func<IActionResult>? onRefused = null)
    {
        try
        {
            return handler();
        }
        catch (AuthorizationException exception)
        {
            // Its own catch, before DomainException (its base), so the warning needs no type test.
            Write($"Cảnh báo: từ chối quyền. {Describe(page)}{Environment.NewLine}{exception.Message}");
            return Refuse(page, exception.Message, onRefused);
        }
        catch (DomainException exception)
        {
            return Refuse(page, exception.Message, onRefused);
        }
        catch (DataAccessException exception)
        {
            Write($"{Describe(page)}{Environment.NewLine}{exception}");
            return Refuse(page, DataAccessMessage, onRefused);
        }
    }

    /// <summary>
    /// Appends one entry to <c>logs/error.log</c>: time, then the exception's type, message and stack
    /// trace, including the original error inside it (a DataAccessException wraps the SQLite error).
    /// </summary>
    public static void Log(Exception exception)
    {
        Write(exception.ToString());
    }

    private static IActionResult Refuse(PageModel page, string message, Func<IActionResult>? onRefused)
    {
        page.TempData[ToastKeys.Error] = message;
        return onRefused is null ? page.Page() : onRefused();
    }

    // "GET /frm102_nv_ticket, nhân viên 3": the request and who sent it. The login cookie holds only the
    // employee Id (NameIdentifier); before login there is none. The query string is left out: the search boxes put
    // customers' names, phones and emails in it.
    private static string Describe(PageModel page)
    {
        HttpRequest request = page.HttpContext.Request;
        string employee = page.User.FindFirstValue(ClaimTypes.NameIdentifier) is string id
            ? $"nhân viên {id}"
            : "chưa đăng nhập";
        return $"{request.Method} {request.Path}, {employee}";
    }

    private static void Write(string text)
    {
        string entry = $"[{Clock.Now:dd/MM/yyyy HH:mm:ss}] {text}{Environment.NewLine}{Environment.NewLine}";
        lock (LogLock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, entry);
        }
    }
}
