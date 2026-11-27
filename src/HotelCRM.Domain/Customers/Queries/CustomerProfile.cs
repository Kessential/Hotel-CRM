namespace HotelCRM.Domain.Customers.Queries;

/// <summary>
/// Header of the customer 360 page (BM4): the profile and the four totals of the summary strip.
/// The totals are computed from the detail rows when the page is read and are not stored.
/// </summary>
/// <param name="StayCount">Checked-out stays.</param>
/// <param name="TotalSpent">Sum of checked-out stays in VND.</param>
/// <param name="LifetimePoints">Points earned (Q9); spent points are not subtracted.</param>
/// <param name="PointBalance">Points that can still be spent.</param>
public sealed record CustomerProfile(
    int Id,
    string FullName,
    string Phone,
    string Email,
    string IdentityNumber,
    string Nationality,
    DateTime? DateOfBirth,
    bool MarketingConsent,
    string Notes,
    string TierName,
    int StayCount,
    decimal TotalSpent,
    int LifetimePoints,
    int PointBalance);
