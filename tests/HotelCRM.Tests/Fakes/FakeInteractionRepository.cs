using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Fakes;

/// <summary>Interactions kept in memory, in the order they were added.</summary>
internal sealed class FakeInteractionRepository : IInteractionRepository
{
    public List<Interaction> Items { get; } = new();

    public int Add(Interaction interaction)
    {
        Items.Add(interaction);
        return Items.Count;
    }

    public IReadOnlyList<Interaction> GetByCustomer(int customerId)
    {
        return Items.Where(item => item.CustomerId == customerId).ToList();
    }

    public bool HasAnyForCustomer(int customerId)
    {
        return Items.Any(item => item.CustomerId == customerId);
    }
}
