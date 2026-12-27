using HotelCRM.BLL.Services;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;

namespace HotelCRM.GUI.ViewComponents;

/// <summary>
/// The blocks of the customer subsystem on frm001. The home page only places them:
/// <c>@await Component.InvokeAsync("CustomerHome", new { block = CustomerHomeBlock.StayTile })</c>.
/// Blocks share lazy snapshots scoped to this request.
/// </summary>
/// <remarks>
/// A view component is not a page handler, so it cannot use <c>ErrorHandler.Run</c>: a database error goes to the
/// error page, like any other unexpected error.
/// </remarks>
public sealed class CustomerHomeViewComponent : ViewComponent
{
    private readonly Lazy<StayHomeStats> _stays;
    private readonly Lazy<CustomerHomeStats> _loyalty;

    /// <summary>Creates the component on the request's services.</summary>
    public CustomerHomeViewComponent(Lazy<StayHomeStats> stays, Lazy<CustomerHomeStats> loyalty)
    {
        _stays = stays;
        _loyalty = loyalty;
    }

    /// <summary>Draws one block.</summary>
    public IViewComponentResult Invoke(CustomerHomeBlock block)
    {
        switch (block)
        {
            case CustomerHomeBlock.StayTile:
                StayHomeStats stats = _stays.Value;
                return View("StayTile", new StatTile(
                    "Khách đang lưu trú", Fmt.Number(stats.InHouseCount),
                    Note: $"{Fmt.Number(stats.ArrivingToday.Count)} khách nhận phòng hôm nay · {Fmt.Number(stats.LateArrivals.Count)} khách đến trễ"));
            case CustomerHomeBlock.StayWork:
                // A to-do list for those who check guests in and out; the others see nothing here.
                return HttpContext.GetActor().CanManageStays()
                    ? View("StayWork", _stays.Value)
                    : Content(string.Empty);
            case CustomerHomeBlock.Birthdays:
                return View("Birthdays", _loyalty.Value.Birthdays);
            default:
                IReadOnlyList<TierCount> tiers = _loyalty.Value.Tiers;
                return View("TierChart", new Chart(
                    "Khách theo hạng thành viên", "Hạng", ChartKind.Bar,
                    tiers.Select(tier => tier.TierName).ToList(),
                    [new ChartSeries("Số khách", tiers.Select(tier => (decimal)tier.CustomerCount).ToList())]));
        }
    }
}
