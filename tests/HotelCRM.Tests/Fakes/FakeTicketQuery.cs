using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Hand-written stand-in for the ticket subsystem (TC2-09, TC2-10, until TV1's TicketQuery is ready).
/// A test declares the tickets of each customer and which customers have an open complaint; the fake holds
/// no rule, so it does not work out from a state name whether a complaint is open. Like the real class,
/// it answers only for the ids it is asked about.
/// </summary>
internal sealed class FakeTicketQuery : ITicketQuery
{
    private readonly Dictionary<int, List<CustomerTicket>> _tickets = new();
    private readonly HashSet<int> _customersWithOpenComplaints = new();

    /// <summary>Declares one ticket of a customer, in any state (TC2-10: a closed ticket still blocks deletion).</summary>
    public void AddTicket(int customerId, CustomerTicket ticket)
    {
        if (!_tickets.TryGetValue(customerId, out List<CustomerTicket>? list))
        {
            list = new List<CustomerTicket>();
            _tickets[customerId] = list;
        }

        list.Add(ticket);
    }

    /// <summary>
    /// Declares that the customer has a complaint ticket that is not closed (TC2-09). Such a customer has a
    /// ticket, so <see cref="HasAnyTicket"/> answers true for it too.
    /// </summary>
    public void AddOpenComplaintFor(int customerId)
    {
        _customersWithOpenComplaints.Add(customerId);
    }

    public bool HasAnyTicket(int customerId)
    {
        return _tickets.ContainsKey(customerId) || _customersWithOpenComplaints.Contains(customerId);
    }

    public IReadOnlySet<int> GetCustomersWithOpenComplaints(IReadOnlyCollection<int> customerIds)
    {
        return customerIds.Where(_customersWithOpenComplaints.Contains).ToHashSet();
    }

    public IReadOnlyList<CustomerTicket> GetCustomerTickets(int customerId)
    {
        return _tickets.TryGetValue(customerId, out List<CustomerTicket>? list)
            ? list.OrderByDescending(ticket => ticket.CreatedAt).ToList()
            : Array.Empty<CustomerTicket>();
    }
}
