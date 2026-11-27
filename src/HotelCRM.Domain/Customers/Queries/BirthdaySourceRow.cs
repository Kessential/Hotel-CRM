namespace HotelCRM.Domain.Customers.Queries;

/// <summary>A customer born in one of the asked months, for the birthday list of the home page.</summary>
public sealed record BirthdaySourceRow(int CustomerId, string FullName, string TierName, string Phone, string Email, DateTime DateOfBirth);
