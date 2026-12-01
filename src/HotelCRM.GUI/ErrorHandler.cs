using HotelCRM.Domain.Interfaces;

namespace HotelCRM.GUI;

/// <summary>
/// The one place in the GUI that deals with exceptions (04-quy-tac.md 2.2): it writes unexpected and
/// database errors to <c>logs/error.log</c> next to the program, so the page never shows a stack trace.
/// </summary>
public static class ErrorHandler
{
    private static readonly string LogPath = Path.Combine(AppContext.BaseDirectory, "logs", "error.log");

    // Requests run in parallel; the lock keeps two entries from being written into each other.
    private static readonly Lock LogLock = new();

    // ErrorHandler is static, so it cannot receive IClock by constructor; it still reads the time
    // through SystemClock, the only class that calls DateTime.Now.
    private static readonly IClock Clock = new SystemClock();

    /// <summary>
    /// Appends one entry to <c>logs/error.log</c>: time, then the exception's type, message and stack
    /// trace, including the original error inside it (a DataAccessException wraps the SQLite error).
    /// </summary>
    public static void Log(Exception exception)
    {
        string entry = $"[{Clock.Now:dd/MM/yyyy HH:mm:ss}] {exception}{Environment.NewLine}{Environment.NewLine}";
        lock (LogLock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, entry);
        }
    }
}
