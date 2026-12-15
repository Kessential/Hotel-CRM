using HotelCRM.Domain.Staff;

namespace HotelCRM.GUI;

/// <summary>
/// The logged-in employee (<c>actor</c>) of the current request. The login cookie holds only the
/// employee Id; on every request Program.cs (cookie event OnValidatePrincipal) reloads the employee from
/// the <c>employees</c> table and stores it in <see cref="HttpContext.Items"/>, which lives for that request
/// only. Nothing static keeps who is logged in.
/// </summary>
public static class ActorExtensions
{
    // A private object, not a string, as the Items key: no other code can read or overwrite it by name.
    private static readonly object ActorKey = new();

    /// <summary>
    /// The employee of this request, for pages behind [Authorize] (every page except frm000_login and Error),
    /// which pass it to the services as <c>actor</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Nobody is logged in: a programming error (the page was opened to anonymous users), shown as the error page.
    /// </exception>
    public static Employee GetActor(this HttpContext context)
    {
        return context.FindActor()
            ?? throw new InvalidOperationException("Trang cần người đăng nhập nhưng request không có actor.");
    }

    /// <summary>
    /// The employee of this request, or null when nobody is logged in. For _Layout and the Error page,
    /// which also run for anonymous requests.
    /// </summary>
    public static Employee? FindActor(this HttpContext context)
    {
        return context.Items.TryGetValue(ActorKey, out object? actor) ? actor as Employee : null;
    }

    /// <summary>Stores the employee loaded for this request. Only the cookie event in Program.cs calls it.</summary>
    internal static void SetActor(this HttpContext context, Employee actor)
    {
        context.Items[ActorKey] = actor;
    }
}
