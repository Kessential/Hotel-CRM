namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// Boundary interface: the questions the customer subsystem (TV2) asks about tickets. Declared by TV2,
/// implemented by TV1 (<c>TicketQuery</c>); tests use <c>FakeTicketQuery</c>. Signature agreed 29/11
/// (07-thiet-ke-lop.md, sections 6.2 and 6.3). Only ids, booleans and a small record cross the boundary,
/// never <c>SupportTicket</c>, so <c>Domain/Customers</c> does not depend on <c>Domain/Tickets</c>.
/// </summary>
public interface ITicketQuery
{
    /// <summary>L5, Q13: whether the customer has at least one ticket, in any state.</summary>
    bool HasAnyTicket(int customerId);

    /// <summary>
    /// L4, Q11: the customers among <paramref name="customerIds"/> who have a complaint ticket that is not closed.
    /// One query for the whole list.
    /// </summary>
    IReadOnlySet<int> GetCustomersWithOpenComplaints(IReadOnlyCollection<int> customerIds);

    /// <summary>
    /// Proposed 28/11, accepted by TV1 29/11: the tickets of one customer for the 360 profile (frm201),
    /// newest first. A customer without tickets gets an empty list.
    /// </summary>
    IReadOnlyList<CustomerTicket> GetCustomerTickets(int customerId);
}
