namespace HotelCRM.BLL.Services;

/// <summary>How many customers are in one tier.</summary>
/// <param name="TierName">One <see cref="Domain.Customers.MembershipTier.Name"/>.</param>
/// <param name="CustomerCount">Customers whose stored tier is this one.</param>
public sealed record TierCount(string TierName, int CustomerCount);
