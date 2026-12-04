namespace HotelCRM.Domain.Customers;

/// <summary>
/// Filter bar of the customer grid (frm201): every condition that is set must hold. An empty filter matches
/// every customer.
/// </summary>
/// <param name="Keyword">Part of the name, phone, email or identity number; null or blank means any.</param>
/// <param name="TierName">One <see cref="MembershipTier.Name"/>; null means every tier.</param>
/// <param name="Nationality">Exact nationality; null or blank means any.</param>
/// <param name="ConsentOnly">Only customers who agreed to receive offers.</param>
public sealed record CustomerFilter(
    string? Keyword = null,
    string? TierName = null,
    string? Nationality = null,
    bool ConsentOnly = false);
