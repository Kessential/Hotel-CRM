using HotelCRM.Business.Reporting;
using HotelCRM.Business.Services;
using HotelCRM.Domain.Customers.Queries;
using Microsoft.AspNetCore.Mvc;

namespace HotelCRM.GUI.ViewComponents;

/// <summary>
/// TV2's block of the home page (frm001, B6): today's customer figures and the birthdays of the next 30 days.
/// A View Component so the home page only places blocks; each subsystem writes its own.
/// </summary>
public sealed class CustomerHighlightsViewComponent : ViewComponent
{
    /// <summary>Days ahead shown in the birthday list (one BIRTHDAY campaign month).</summary>
    public const int BirthdayWindowDays = 30;

    private readonly DashboardService _dashboard;

    /// <summary>The service comes from Program.cs (Composition Root).</summary>
    public CustomerHighlightsViewComponent(DashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    /// <summary>Reads the figures for today (machine date until IClock exists).</summary>
    public IViewComponentResult Invoke()
    {
        DateTime today = DateTime.Today;
        HomeStats stats = _dashboard.GetHomeStats(today);
        IReadOnlyList<UpcomingBirthday> birthdays = _dashboard.GetUpcomingBirthdays(today, BirthdayWindowDays);
        return View((stats, birthdays));
    }
}
