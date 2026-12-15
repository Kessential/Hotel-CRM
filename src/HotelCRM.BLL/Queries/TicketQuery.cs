using HotelCRM.BLL.Factories;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Queries;

/// <summary>
/// Answers the customer subsystem's questions about tickets (L4, L5, frm201). Built on the ticket repository
/// only, not on <c>TicketService</c>, so the services of the two subsystems never call each other. Every method
/// is one query; none opens a transaction, so a call joins the caller's.
/// </summary>
public sealed class TicketQuery : ITicketQuery
{
    private readonly ITicketRepository _tickets;
    private readonly IReadOnlyDictionary<string, TicketFactory> _factories;

    /// <summary>Creates the query object.</summary>
    /// <param name="tickets">The request's ticket repository.</param>
    /// <param name="factories">The table of ticket kinds built in <c>Program.cs</c>; it names each kind.</param>
    public TicketQuery(ITicketRepository tickets, IReadOnlyDictionary<string, TicketFactory> factories)
    {
        _tickets = tickets;
        _factories = factories;
    }

    /// <inheritdoc />
    public bool HasAnyTicket(int customerId)
    {
        return _tickets.ExistsForCustomer(customerId);
    }

    /// <inheritdoc />
    public IReadOnlySet<int> GetCustomersWithOpenComplaints(IReadOnlyCollection<int> customerIds)
    {
        // The repository returns an empty set for an empty id list without querying.
        return _tickets.FindCustomersWithOpenComplaints(customerIds);
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerTicket> GetCustomerTickets(int customerId)
    {
        return _tickets.GetByCustomer(customerId).Select(ToCustomerTicket).ToList();
    }

    // Only a small record crosses the boundary. The kind is named by its factory and the state by the state
    // object, so a new kind of ticket needs no change here.
    private CustomerTicket ToCustomerTicket(SupportTicket ticket)
    {
        return new CustomerTicket(
            ticket.Id,
            TicketFactory.Find(_factories, ticket.TypeName).DisplayName,
            ticket.Title,
            ticket.State.DisplayName,
            ticket.CreatedAt);
    }
}
