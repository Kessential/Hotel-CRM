using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Fakes;

/// <summary>Customers kept in a list; counts saves.</summary>
internal sealed class FakeCustomerRepository : ICustomerRepository
{
    public List<Customer> Items { get; } = new();

    public int SaveCount { get; private set; }

    public Customer GetRequired(int customerId)
    {
        return Items.FirstOrDefault(c => c.Id == customerId)
            ?? throw new BusinessRuleException($"Customer {customerId} does not exist.");
    }

    public void Save(Customer customer)
    {
        SaveCount++;
    }
}
