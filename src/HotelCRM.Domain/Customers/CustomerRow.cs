namespace HotelCRM.Domain.Customers;

/// <summary>One row of the customer grid (frm201); each column is a field of BM4.</summary>
/// <param name="Id">Customer Id, shown as "Mã KH".</param>
/// <param name="FullName">Full name.</param>
/// <param name="Phone">Phone number.</param>
/// <param name="Email">Email address.</param>
/// <param name="Nationality">Nationality.</param>
/// <param name="TierName">Stored tier, one <see cref="MembershipTier.Name"/>.</param>
/// <param name="MarketingConsent">Whether the customer agreed to receive offers.</param>
public sealed record CustomerRow(
    int Id,
    string FullName,
    string Phone,
    string Email,
    string Nationality,
    string TierName,
    bool MarketingConsent);
