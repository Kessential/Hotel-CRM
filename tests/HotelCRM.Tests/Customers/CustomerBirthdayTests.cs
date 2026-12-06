using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Customers;

/// <summary>Short checks of <see cref="Customer.NextBirthday"/> (home page, frm001).</summary>
public class CustomerBirthdayTests
{
    [Theory]
    [InlineData("1990-12-05", "2026-12-05", "2026-12-05")] // today counts
    [InlineData("1990-12-04", "2026-12-05", "2027-12-04")] // passed yesterday: next year
    [InlineData("1985-01-04", "2026-12-05", "2027-01-04")] // across the new year
    [InlineData("2000-02-29", "2027-02-01", "2027-02-28")] // 2027 has no 29/02
    [InlineData("2000-02-29", "2027-03-01", "2028-02-29")] // and the leap year gets it back
    public void NextBirthday_FromToday_FirstOneNotInThePast(string born, string today, string expected)
    {
        DateTime next = Customer.NextBirthday(DateTime.Parse(born), DateTime.Parse(today));

        Assert.Equal(DateTime.Parse(expected), next);
    }
}
