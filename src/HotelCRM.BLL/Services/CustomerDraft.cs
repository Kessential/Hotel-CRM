namespace HotelCRM.BLL.Services;

/// <summary>The fields of BM4 as the add and edit modals of frm201 hand them to <see cref="CustomerService"/>.</summary>
public sealed record CustomerDraft(
    string FullName,
    string Phone,
    string Email,
    string IdentityNumber,
    string Nationality,
    DateTime? DateOfBirth,
    bool MarketingConsent,
    string Notes);
