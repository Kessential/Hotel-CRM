namespace HotelCRM.Domain.Interfaces;

/// <summary>What the customer care subsystem needs to know about customers. Implemented by TV2 (CustomerDirectory).</summary>
public interface ICustomerDirectory
{
    /// <summary>
    /// frm102: customers whose name, phone or email contains <paramref name="keyword"/>, ordered by name, at most 20.
    /// An empty keyword returns an empty list.
    /// </summary>
    IReadOnlyList<CustomerSummary> Search(string keyword);

    /// <summary>
    /// frm103 filter by customer: ids of every customer whose name, phone or email contains <paramref name="keyword"/>,
    /// with no limit, so that no ticket is left out. An empty keyword returns an empty set.
    /// </summary>
    IReadOnlyCollection<int> FindIds(string keyword);

    /// <summary>frm104 header, TicketService: one customer.</summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No customer has this id ("Không tìm thấy khách hàng 31.").</exception>
    CustomerSummary GetSummary(int customerId);

    /// <summary>L1, Q3: SLA factor and priority boost of the customer's current tier.</summary>
    /// <exception cref="HotelCRM.Domain.Common.BusinessRuleException">No customer has this id ("Không tìm thấy khách hàng 31.").</exception>
    CustomerSlaProfile GetSlaProfile(int customerId);

    /// <summary>
    /// frm103 grid, R2: many customers in one query (tier = current tier). Ids with no customer are left out.
    /// An empty list returns an empty dictionary without querying.
    /// </summary>
    IReadOnlyDictionary<int, CustomerSummary> GetSummaries(IReadOnlyCollection<int> customerIds);
}
