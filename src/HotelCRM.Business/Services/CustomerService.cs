using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Domain.Paging;

namespace HotelCRM.Business.Services;

/// <summary>
/// Use case UC07 "Quản lý hồ sơ khách 360" (F5, frm201). This first part covers the read side:
/// searching customers and opening one profile. Every role may read customers (permission matrix),
/// so these methods take no actor; register, update and delete will check the actor.
/// </summary>
public sealed class CustomerService
{
    private readonly ICustomerProfileQuery _profiles;

    /// <summary>Creates the service over the read query of the customer pages.</summary>
    public CustomerService(ICustomerProfileQuery profiles)
    {
        _profiles = profiles;
    }

    /// <summary>One page of the customer list, filtered and sorted by the database.</summary>
    public PagedResult<CustomerListRow> Search(CustomerSearch search, PageRequest page)
    {
        return _profiles.Search(search, page);
    }

    /// <summary>
    /// Profile and totals of one customer for the header of the 360 page, or null when the Id does not
    /// exist (for example an old link); the page then shows "not found" instead of an error.
    /// </summary>
    public CustomerProfile? FindProfile(int customerId)
    {
        return _profiles.FindProfile(customerId);
    }

    /// <summary>Stays of the customer, newest first (tab "Lưu trú").</summary>
    public IReadOnlyList<CustomerStayRow> GetStays(int customerId)
    {
        return _profiles.GetStays(customerId);
    }

    /// <summary>Interactions with the customer, newest first (tab "Tương tác").</summary>
    public IReadOnlyList<CustomerInteractionRow> GetInteractions(int customerId)
    {
        return _profiles.GetInteractions(customerId);
    }

    /// <summary>Point ledger of the customer, newest first (tab "Giao dịch điểm").</summary>
    public IReadOnlyList<PointLedgerRow> GetPointLedger(int customerId)
    {
        return _profiles.GetPointLedger(customerId);
    }
}
