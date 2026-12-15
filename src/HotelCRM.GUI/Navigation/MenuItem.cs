using HotelCRM.Domain.Staff;

namespace HotelCRM.GUI.Navigation;

/// <summary>One sidebar entry. <paramref name="Path"/> is the Razor page name, e.g. "/frm201_dm_customer".</summary>
/// <param name="VisibleTo">
/// [TV1] Which employees see the entry, asked with the Employee's own Can…() methods (09-giao-dien.md 3.2, 4.2);
/// null means every role. Hiding an entry is only the second barrier: the service still calls EnsureCan…().
/// </param>
public sealed record MenuItem(string Path, string Title, string Group, string Icon,
    Func<Employee, bool>? VisibleTo = null)
{
    /// <summary>The three digits of the page code ("/frm201_dm_customer" gives "201").</summary>
    public string Code => Path.Substring(4, 3);

    /// <summary>[TV1] Whether the sidebar shows this entry to the logged-in employee.</summary>
    public bool IsVisibleTo(Employee actor) => VisibleTo is null || VisibleTo(actor);
}
