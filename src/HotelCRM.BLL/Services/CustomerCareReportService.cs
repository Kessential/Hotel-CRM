using System.Globalization;
using HotelCRM.BLL.Factories;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC06 (F4.2): the customer care reports of frm106, R1 performance of the agents and R2 tickets and SLA by type,
/// month and tier. Only the administrator and the manager may read them (Q6). Lateness is judged at the time of
/// the clock, so an open ticket becomes late while the page is reloaded.
/// </summary>
public sealed class CustomerCareReportService
{
    private const string TotalLabel = "Tổng";

    // Display order of the tiers, lowest first. The tier belongs to the customer subsystem and only its name
    // crosses the boundary (CustomerSummary.TierName), so the order is written here; a name not in the list
    // (a tier added later) comes after these, by name.
    private static readonly string[] TierOrder = ["Standard", "Silver", "Gold", "VIP"];

    private readonly ICustomerCareReportQuery _query;
    private readonly ICustomerDirectory _customers;
    private readonly IReadOnlyList<TicketFactory> _ticketTypes;
    private readonly IClock _clock;

    /// <summary>Creates the service on the request's report query and the registered ticket types.</summary>
    /// <param name="query">R1 and R2 queries of the DAL.</param>
    /// <param name="customers">The customer subsystem, for the current tier of many customers at once.</param>
    /// <param name="ticketTypes">The ticket factories registered in Program.cs: names and order of the types.</param>
    /// <param name="clock">"Now" for lateness of open tickets.</param>
    public CustomerCareReportService(
        ICustomerCareReportQuery query,
        ICustomerDirectory customers,
        IReadOnlyList<TicketFactory> ticketTypes,
        IClock clock)
    {
        _query = query;
        _customers = customers;
        _ticketTypes = ticketTypes;
        _clock = clock;
    }

    /// <summary>R1: one line per customer care agent over the tickets created from <paramref name="from"/> to <paramref name="to"/>.</summary>
    /// <param name="actor">The logged-in employee.</param>
    /// <param name="from">First day of creation, included.</param>
    /// <param name="to">Last day of creation, included.</param>
    /// <exception cref="AuthorizationException">The actor may not see reports.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<AgentPerformanceRow> GetAgentPerformance(Employee actor, DateTime from, DateTime to)
    {
        actor.EnsureCanViewReports();
        return _query.GetAgentPerformance(from, to, _clock.Now);
    }

    /// <summary>
    /// R2 (<c>10-kiem-thu.md</c> 4):
    /// 1. reads the four group counts per type, month of creation and customer, in one query;
    /// 2. asks the customer subsystem once for the current tier of every customer in the result;
    /// 3. adds the counts up by type, by month and by tier, and once more for the total line.
    /// </summary>
    /// <param name="actor">The logged-in employee.</param>
    /// <param name="from">First day of creation, included.</param>
    /// <param name="to">Last day of creation, included.</param>
    /// <exception cref="AuthorizationException">The actor may not see reports.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public TicketSlaReport GetTicketSla(Employee actor, DateTime from, DateTime to)
    {
        actor.EnsureCanViewReports();
        IReadOnlyList<TicketSlaCount> counts = _query.GetSlaCounts(from, to, _clock.Now);
        // Every customer exists: tickets.CustomerId is a foreign key.
        IReadOnlyDictionary<int, CustomerSummary> customers =
            _customers.GetSummaries(counts.Select(count => count.CustomerId).Distinct().ToList());

        List<string> typeKeys = _ticketTypes.Select(type => type.TypeKey).ToList();
        IReadOnlyList<SlaGroupRow> byType = Group(
            counts,
            count => count.Type,
            // A type no longer registered keeps its stored key and comes last.
            key => _ticketTypes.FirstOrDefault(type => type.TypeKey == key)?.DisplayName ?? key,
            groups => groups.OrderBy(group => OrderOf(typeKeys, group.Key)).ThenBy(group => group.Key, StringComparer.Ordinal));
        IReadOnlyList<SlaGroupRow> byMonth = Group(
            counts,
            count => new DateTime(count.Year, count.Month, 1),
            month => month.ToString("MM/yyyy", CultureInfo.InvariantCulture),
            groups => groups.OrderBy(group => group.Key));
        IReadOnlyList<SlaGroupRow> byTier = Group(
            counts,
            count => customers[count.CustomerId].TierName,
            tier => tier,
            groups => groups.OrderBy(group => OrderOf(TierOrder, group.Key)).ThenBy(group => group.Key, StringComparer.Ordinal));

        return new TicketSlaReport(byType, byMonth, byTier, Sum(TotalLabel, counts));
    }

    private static IReadOnlyList<SlaGroupRow> Group<TKey>(
        IEnumerable<TicketSlaCount> counts,
        Func<TicketSlaCount, TKey> key,
        Func<TKey, string> label,
        Func<IEnumerable<IGrouping<TKey, TicketSlaCount>>, IEnumerable<IGrouping<TKey, TicketSlaCount>>> order)
    {
        return order(counts.GroupBy(key))
            .Select(group => Sum(label(group.Key), group))
            .ToList();
    }

    private static SlaGroupRow Sum(string label, IEnumerable<TicketSlaCount> counts)
    {
        var list = counts.ToList();
        return new SlaGroupRow(
            label,
            list.Sum(count => count.ResolvedOnTime),
            list.Sum(count => count.ResolvedLate),
            list.Sum(count => count.OpenOnTime),
            list.Sum(count => count.OpenOverdue));
    }

    // Position in the known list; anything else after it.
    private static int OrderOf(IReadOnlyList<string> known, string value)
    {
        int index = known.ToList().IndexOf(value);
        return index < 0 ? known.Count : index;
    }
}
