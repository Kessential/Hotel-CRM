namespace HotelCRM.Domain.Customers;

/// <summary>
/// Reads customers from storage. Implemented by the DAL (<c>CustomerRepository</c>) on the <c>customers</c> table;
/// <see cref="Customer.LifetimePoints"/> is summed from the Stay and Goodwill lines of <c>point_transactions</c>
/// in the same query. Read only for now: the writes come with <c>CustomerService</c> (UC07).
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
}
