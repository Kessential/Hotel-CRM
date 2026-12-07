namespace HotelCRM.BLL.Services;

/// <summary>The customer figures of the home page (frm001).</summary>
/// <param name="Tiers">Customers per tier, lowest tier first; every tier is listed, even with none.</param>
/// <param name="Birthdays">Customers with a birthday in the coming days, soonest first.</param>
public sealed record CustomerHomeStats(
    IReadOnlyList<TierCount> Tiers,
    IReadOnlyList<UpcomingBirthday> Birthdays);
