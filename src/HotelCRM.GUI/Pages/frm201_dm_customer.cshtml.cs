using HotelCRM.Business.Services;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Domain.Paging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// frm201 "Hồ sơ khách 360" (F5, UC07, BM4). Master-Detail as two views of one page:
/// without <c>id</c> it lists customers (filter, sort, paging); with <c>id</c> it shows one customer,
/// the summary strip and one tab of details. Only the open tab is read from the database.
/// </summary>
public sealed class frm201_dm_customerModel : PageModel
{
    /// <summary>Tab keys in the URL (?tab=): stays, interactions, point ledger.</summary>
    public const string StaysTab = "stays";
    public const string InteractionsTab = "it";
    public const string PointsTab = "pts";

    private readonly CustomerService _customers;

    /// <summary>The service comes from Program.cs (Composition Root).</summary>
    public frm201_dm_customerModel(CustomerService customers)
    {
        _customers = customers;
    }

    /// <summary>Customer to show; null shows the list.</summary>
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    /// <summary>Open tab of the detail view.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Tab { get; set; }

    /// <summary>Filter: part of the name, phone or email.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    /// <summary>Filter: tier name (Standard, Silver, Gold, VIP) or empty for all.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Tier { get; set; }

    /// <summary>Filter: only customers who agree to receive offers.</summary>
    [BindProperty(SupportsGet = true)]
    public bool Consent { get; set; }

    /// <summary>Page number. Named "p" in the URL because Razor Pages keeps "page" for the page name.</summary>
    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;

    /// <summary>Sort key; the query ignores keys it does not allow.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; }

    /// <summary>Sort from high to low.</summary>
    [BindProperty(SupportsGet = true)]
    public bool Desc { get; set; }

    /// <summary>Customer list (list view).</summary>
    public PagedResult<CustomerListRow>? List { get; private set; }

    /// <summary>Header of the detail view; null with an Id means the customer was not found.</summary>
    public CustomerProfile? Profile { get; private set; }

    /// <summary>Rows of the "Lưu trú" tab.</summary>
    public IReadOnlyList<CustomerStayRow> Stays { get; private set; } = [];

    /// <summary>Rows of the "Tương tác" tab.</summary>
    public IReadOnlyList<CustomerInteractionRow> Interactions { get; private set; } = [];

    /// <summary>Rows of the "Giao dịch điểm" tab.</summary>
    public IReadOnlyList<PointLedgerRow> Ledger { get; private set; } = [];

    /// <summary>Reads the list, or the profile and the rows of the open tab.</summary>
    public void OnGet()
    {
        if (Id is not int id)
        {
            List = _customers.Search(new CustomerSearch(Q, Tier, Consent), new PageRequest(PageNumber, sort: Sort, descending: Desc));
            return;
        }

        Profile = _customers.FindProfile(id);
        if (Profile is null)
        {
            return;
        }

        if (Tab == InteractionsTab)
        {
            Interactions = _customers.GetInteractions(id);
        }
        else if (Tab == PointsTab)
        {
            Ledger = _customers.GetPointLedger(id);
        }
        else
        {
            Tab = StaysTab;
            Stays = _customers.GetStays(id);
        }
    }
}
