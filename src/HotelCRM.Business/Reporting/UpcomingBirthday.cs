namespace HotelCRM.Business.Reporting;

/// <summary>A customer whose birthday comes within the asked number of days (home page, prepares BIRTHDAY campaigns).</summary>
/// <param name="NextBirthday">Date of the coming birthday; 28/02 for someone born on 29/02 in a non-leap year.</param>
/// <param name="DaysLeft">0 when the birthday is today.</param>
/// <param name="TurningAge">Age reached on that birthday.</param>
public sealed record UpcomingBirthday(
    int CustomerId,
    string FullName,
    string TierName,
    string Phone,
    string Email,
    DateTime NextBirthday,
    int DaysLeft,
    int TurningAge);
