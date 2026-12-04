using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Hand-written stand-in for the customer subsystem. Lets the ticket tests run without any class of
/// <c>Domain/Customers</c>: a customer is just an Id with an SLA profile.
/// </summary>
internal sealed class FakeCustomerDirectory : ICustomerDirectory
{
    private readonly Dictionary<int, CustomerSlaProfile> _profiles = new();

    /// <summary>The Ids of each <see cref="GetSummaries"/> call, in order.</summary>
    public List<IReadOnlyCollection<int>> SummaryRequests { get; } = new();

    /// <summary>Registers a customer with the SLA numbers of their tier.</summary>
    public void Add(int customerId, CustomerSlaProfile profile)
    {
        _profiles[customerId] = profile;
    }

    public IReadOnlyList<CustomerSummary> Search(string keyword)
    {
        return FindIds(keyword)
            .Select(GetSummary)
            .OrderBy(customer => customer.FullName, StringComparer.Ordinal)
            .Take(20)
            .ToList();
    }

    public IReadOnlyCollection<int> FindIds(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return Array.Empty<int>();
        }

        return _profiles.Keys
            .Select(GetSummary)
            .Where(customer => customer.FullName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || customer.Phone.Contains(keyword))
            .Select(customer => customer.Id)
            .ToList();
    }

    public IReadOnlyDictionary<int, CustomerSummary> GetSummaries(IReadOnlyCollection<int> customerIds)
    {
        SummaryRequests.Add(customerIds);
        return customerIds.Where(_profiles.ContainsKey).Distinct().ToDictionary(id => id, GetSummary);
    }

    public CustomerSummary GetSummary(int customerId)
    {
        EnsureKnown(customerId);
        return new CustomerSummary(customerId, $"Customer {customerId}", "0900000000", "Standard");
    }

    public CustomerSlaProfile GetSlaProfile(int customerId)
    {
        EnsureKnown(customerId);
        return _profiles[customerId];
    }

    private void EnsureKnown(int customerId)
    {
        if (!_profiles.ContainsKey(customerId))
        {
            throw new BusinessRuleException($"Không tìm thấy khách hàng {customerId}.");
        }
    }
}
