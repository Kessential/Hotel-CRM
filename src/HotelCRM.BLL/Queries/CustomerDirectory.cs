using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.BLL.Queries;

/// <summary>
/// Answers the customer care subsystem's questions about customers (L1, R2, frm102–frm104). Built on the
/// customer repository only, not on <c>CustomerService</c>, so the services of the two subsystems never call
/// each other. Every method is one query; none opens a transaction, so a call joins the caller's.
/// </summary>
public sealed class CustomerDirectory : ICustomerDirectory
{
    // ICustomerDirectory.Search: frm102 shows at most 20 customers to pick from.
    private const int SearchLimit = 20;

    private readonly ICustomerRepository _customers;

    /// <summary>Creates the directory on the request's customer repository.</summary>
    public CustomerDirectory(ICustomerRepository customers)
    {
        _customers = customers;
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerSummary> Search(string keyword)
    {
        string trimmed = (keyword ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return [];
        }

        return _customers.Search(trimmed, SearchLimit).Select(ToSummary).ToList();
    }

    /// <inheritdoc />
    public IReadOnlyCollection<int> FindIds(string keyword)
    {
        string trimmed = (keyword ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return [];
        }

        return _customers.FindIds(trimmed);
    }

    /// <inheritdoc />
    public CustomerSummary GetSummary(int customerId)
    {
        return ToSummary(GetRequired(customerId));
    }

    /// <summary>
    /// Q3: <see cref="MembershipTier.SlaFactor"/> and <see cref="MembershipTier.PriorityBoost"/> of the
    /// customer's tier. The tier object supplies both numbers, so no code here depends on which tier it is.
    /// </summary>
    /// <exception cref="BusinessRuleException">No customer has this id ("Không tìm thấy khách hàng 31.").</exception>
    public CustomerSlaProfile GetSlaProfile(int customerId)
    {
        MembershipTier tier = GetRequired(customerId).Tier;
        return new CustomerSlaProfile(tier.SlaFactor, tier.PriorityBoost);
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, CustomerSummary> GetSummaries(IReadOnlyCollection<int> customerIds)
    {
        // The repository returns an empty list for an empty id list without querying.
        return _customers.FindByIds(customerIds).ToDictionary(customer => customer.Id, ToSummary);
    }

    // "Not found" is the one error thrown outside the Domain: there is no customer object to ask (07 6.1).
    private Customer GetRequired(int customerId)
    {
        return _customers.FindById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng {customerId}.");
    }

    private static CustomerSummary ToSummary(Customer customer)
    {
        return new CustomerSummary(customer.Id, customer.FullName, customer.Phone, customer.Tier.Name);
    }
}
