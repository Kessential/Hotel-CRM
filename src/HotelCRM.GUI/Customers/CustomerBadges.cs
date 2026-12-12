using HotelCRM.GUI.Ui;

namespace HotelCRM.GUI.Customers;

/// <summary>
/// Shared badge helpers for the customer subsystem pages (frm201, frm205, frm207): builds a
/// <see cref="StatusBadge"/> for a membership tier in one place so changing the tier tone only
/// touches this class.
/// </summary>
public static class CustomerBadges
{
    /// <summary>Badge of a customer's membership tier.</summary>
    public static StatusBadge Tier(string tierName)
    {
        return new StatusBadge(tierName, Tone.Accent);
    }
}
