using HotelCRM.Domain.Paging;

namespace HotelCRM.Domain.Customers.Queries;

/// <summary>
/// Read side of the customer 360 page (frm201, UC07, BM4). Declared in Domain because the SQLite
/// implementation lives in DAL, which may only reference Domain. Every method is one JOIN query.
/// </summary>
public interface ICustomerProfileQuery
{
    /// <summary>
    /// One page of customers matching <paramref name="search"/>. Allowed sort keys:
    /// "id", "name", "tier", "stays", "spend", "balance"; any other key gives the default order (by Id).
    /// </summary>
    PagedResult<CustomerListRow> Search(CustomerSearch search, PageRequest page);

    /// <summary>Profile and totals of one customer, or null when there is no such customer.</summary>
    CustomerProfile? FindProfile(int customerId);

    /// <summary>Every booking of the customer, newest check-in first.</summary>
    IReadOnlyList<CustomerStayRow> GetStays(int customerId);

    /// <summary>Every interaction with the customer, newest first.</summary>
    IReadOnlyList<CustomerInteractionRow> GetInteractions(int customerId);

    /// <summary>The point ledger, newest first, each line with the balance after it.</summary>
    IReadOnlyList<PointLedgerRow> GetPointLedger(int customerId);
}
