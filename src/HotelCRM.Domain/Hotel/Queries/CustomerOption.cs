namespace HotelCRM.Domain.Hotel.Queries;

/// <summary>A customer offered in the booking form.</summary>
public sealed record CustomerOption(int CustomerId, string FullName, string Phone);
