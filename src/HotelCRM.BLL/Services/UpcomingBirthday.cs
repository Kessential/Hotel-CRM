namespace HotelCRM.BLL.Services;

/// <summary>A customer whose birthday is coming, with the ways to reach them.</summary>
/// <param name="CustomerId">The customer.</param>
/// <param name="FullName">Full name.</param>
/// <param name="Phone">Phone number.</param>
/// <param name="Email">Email address.</param>
/// <param name="Date">Day of the coming birthday.</param>
/// <param name="DaysLeft">Days from today to that day; 0 when it is today.</param>
public sealed record UpcomingBirthday(
    int CustomerId, string FullName, string Phone, string Email, DateTime Date, int DaysLeft);
