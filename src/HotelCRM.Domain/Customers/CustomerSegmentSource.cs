namespace HotelCRM.Domain.Customers;

/// <summary>
/// What the campaign service needs of one customer to build the segment candidate of the Strategy
/// (<c>SegmentCandidate</c>, BLL) and to apply Q11, read for every customer in one query. The Strategy types live
/// in the BLL, which the DAL cannot see, so the repository returns this record and the service maps it.
/// </summary>
/// <param name="CustomerId">The customer.</param>
/// <param name="FullName">Full name, for the preview list.</param>
/// <param name="Tier">Stored membership tier.</param>
/// <param name="DateOfBirth">Date of birth, or null when not given.</param>
/// <param name="MarketingConsent">Whether the customer agreed to receive offers (Q11).</param>
/// <param name="StayCheckOutDates">When each completed stay was checked out, oldest first; empty if none.</param>
public sealed record CustomerSegmentSource(
    int CustomerId,
    string FullName,
    MembershipTier Tier,
    DateTime? DateOfBirth,
    bool MarketingConsent,
    IReadOnlyList<DateTime> StayCheckOutDates);
