using HotelCRM.Domain.Paging;

namespace HotelCRM.Domain.Customers;

/// <summary>
/// Reads and writes customers. Implemented by the DAL (<c>CustomerRepository</c>) on the <c>customers</c> table;
/// <see cref="Customer.LifetimePoints"/> is not stored but summed from the Stay and Goodwill lines of
/// <c>point_transactions</c> in the same query.
/// </summary>
public interface ICustomerRepository
{
    /// <summary>Returns the customer with the given Id, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Customer? FindById(int id);

    /// <summary>
    /// Returns the customers with the given Ids in one query, in Id order. Ids with no customer are left out;
    /// an empty list returns an empty list without querying.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Customer> FindByIds(IReadOnlyCollection<int> ids);

    /// <summary>
    /// Customers whose name, phone or email contains <paramref name="keyword"/> (letters A–Z in any case),
    /// ordered by name, at most <paramref name="limit"/>. The caller decides what an empty keyword means.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Customer> Search(string keyword, int limit);

    /// <summary>Ids of every customer whose name, phone or email contains <paramref name="keyword"/>, with no limit.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<int> FindIds(string keyword);

    /// <summary>
    /// One page of the customer grid (frm201) for <paramref name="filter"/>, with the number of customers that
    /// match it. Sort keys are the property names of <see cref="CustomerRow"/>; an unknown key sorts by Id.
    /// Tier sorts by rank (Standard first), not by name.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    PagedResult<CustomerRow> SearchPage(CustomerFilter filter, PageRequest page);

    /// <summary>
    /// Q7 lookup: which of the phone, email (ignoring case) and identity number of <paramref name="customer"/>
    /// another customer already uses. The customer's own row is left out, so an update does not clash with itself.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    CustomerDuplicates FindDuplicates(Customer customer);

    /// <summary>
    /// Segment data of every customer for a care campaign (Q11, Strategy), in one query with the check-out times of
    /// their completed stays, ordered by Id. Every customer is read: a segment may pick anyone.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<CustomerSegmentSource> GetSegmentSources();

    /// <summary>Saves a new customer and returns the Id SQLite gave it; <see cref="Customer.Id"/> is ignored.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">
    /// The row could not be written, for example a unique column is already used.
    /// </exception>
    int Add(Customer customer);

    /// <summary>
    /// Writes the profile fields and the tier of an existing customer (<see cref="Customer.UpdateProfile"/>,
    /// <see cref="Customer.EarnPoints"/>). Lifetime points are not a column and need no writing: they come from
    /// the ledger lines the caller adds.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written.</exception>
    void Update(Customer customer);

    /// <summary>
    /// Deletes a customer. The service checks Q13 first (<see cref="Customer.EnsureCanBeDeleted"/>); the
    /// RESTRICT foreign keys of the other tables are the second barrier.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">
    /// The row could not be deleted, for example other rows still point to the customer.
    /// </exception>
    void Delete(int id);
}
