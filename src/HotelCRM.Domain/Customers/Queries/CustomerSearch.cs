namespace HotelCRM.Domain.Customers.Queries;

/// <summary>Filter of the customer list on frm201 (UC07).</summary>
/// <param name="Keyword">Part of the name, phone or email; empty means no filter.</param>
/// <param name="TierName">Tier <see cref="MembershipTier.Name"/> to keep, or null for every tier.</param>
/// <param name="ConsentOnly">Keep only customers who agree to receive offers.</param>
public sealed record CustomerSearch(string? Keyword, string? TierName, bool ConsentOnly);
