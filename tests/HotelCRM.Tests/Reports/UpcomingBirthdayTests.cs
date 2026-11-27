using HotelCRM.Business.Reporting;
using HotelCRM.Business.Services;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Reports;

/// <summary>Coming birthdays of the home page: the 30-day window across the new year, today, and 29 February.</summary>
public class UpcomingBirthdayTests
{
    private readonly FakeCustomerReportQuery _query = new();

    private IReadOnlyList<UpcomingBirthday> Upcoming(DateTime today)
    {
        return new DashboardService(_query, new FakeCustomerCareStats()).GetUpcomingBirthdays(today, 30);
    }

    private void Born(int id, DateTime dateOfBirth)
    {
        _query.Birthdays.Add(new BirthdaySourceRow(id, $"Khách {id}", "Standard", "0900000000", "k@mail.com", dateOfBirth));
    }

    [Fact]
    public void GetUpcomingBirthdays_WindowCrossesNewYear_KeepsJanuaryAndAsksTwoMonths()
    {
        Born(1, new DateTime(1990, 1, 5));
        Born(2, new DateTime(1990, 1, 25));

        IReadOnlyList<UpcomingBirthday> result = Upcoming(new DateTime(2026, 12, 20));

        UpcomingBirthday only = Assert.Single(result);
        Assert.Equal((1, new DateTime(2027, 1, 5), 16, 37), (only.CustomerId, only.NextBirthday, only.DaysLeft, only.TurningAge));
        Assert.Equal([12, 1], _query.AskedMonths);
    }

    [Fact]
    public void GetUpcomingBirthdays_TodayAndYesterday_KeepsTodayOnly()
    {
        Born(1, new DateTime(1995, 11, 28));
        Born(2, new DateTime(1995, 11, 27));

        IReadOnlyList<UpcomingBirthday> result = Upcoming(new DateTime(2026, 11, 28));

        UpcomingBirthday only = Assert.Single(result);
        Assert.Equal((1, 0), (only.CustomerId, only.DaysLeft));
    }

    [Fact]
    public void GetUpcomingBirthdays_BornOn29FebruaryInNonLeapYear_CelebratesOn28February()
    {
        Born(1, new DateTime(1996, 2, 29));

        IReadOnlyList<UpcomingBirthday> result = Upcoming(new DateTime(2027, 2, 20));

        Assert.Equal(new DateTime(2027, 2, 28), Assert.Single(result).NextBirthday);
    }
}
