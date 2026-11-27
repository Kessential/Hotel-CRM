namespace HotelCRM.Domain.Customers;

/// <summary>Storage of customers (table <c>customers</c>).</summary>
public interface ICustomerRepository
{
    /// <summary>The customer with this Id, with <see cref="Customer.LifetimePoints"/> summed from the ledger.</summary>
    /// <exception cref="Common.BusinessRuleException">There is no such customer.</exception>
    Customer GetRequired(int customerId);

    /// <summary>Inserts a new customer or writes back a changed one (profile, tier).</summary>
    void Save(Customer customer);
}
