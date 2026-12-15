namespace HotelCRM.Domain.Customers;

/// <summary>
/// Which unique fields of a customer another customer already uses (Q7). The service passes the three flags to
/// <see cref="Customer.EnsureUnique"/>, which decides and names the duplicated fields.
/// </summary>
/// <param name="PhoneTaken">Another customer has the same phone number.</param>
/// <param name="EmailTaken">Another customer has the same email, ignoring case.</param>
/// <param name="IdentityTaken">Another customer has the same identity number.</param>
public sealed record CustomerDuplicates(bool PhoneTaken, bool EmailTaken, bool IdentityTaken);
