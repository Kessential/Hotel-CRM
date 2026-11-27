using HotelCRM.Domain.Interfaces;

namespace HotelCRM.GUI.Demo;

/// <summary>
/// TEMPORARY stand-in for TV1's <c>CustomerCareStats</c> (L6) so frm207 can show tickets and satisfaction
/// before the ticket and survey tables exist. Replaced by TV1's class with one line in Program.cs.
/// </summary>
public sealed class SampleCustomerCareStats : ICustomerCareStats
{
    private static readonly Dictionary<int, TicketCounts> Tickets = new()
    {
        [1] = new(1, 0),
        [2] = new(3, 1),
        [4] = new(2, 1),
        [5] = new(2, 1),
        [6] = new(1, 0),
        [9] = new(1, 0),
        [13] = new(1, 1),
    };

    /// <summary>Average score of the completed survey of a checked-out booking.</summary>
    private static readonly Dictionary<int, decimal> Surveys = new()
    {
        [401] = 4.6m, [433] = 4.8m, [405] = 4.0m, [447] = 4.4m, [472] = 3.8m, [402] = 5.0m, [421] = 4.6m,
        [455] = 4.2m, [478] = 4.8m, [412] = 3.2m, [430] = 4.0m, [466] = 4.4m, [440] = 4.6m, [481] = 5.0m,
        [450] = 3.6m, [459] = 4.2m, [484] = 4.0m, [463] = 2.8m,
    };

    /// <inheritdoc />
    public IReadOnlyDictionary<int, TicketCounts> GetTicketCounts(IReadOnlyCollection<int> customerIds)
    {
        return Tickets.Where(p => customerIds.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, decimal> GetSurveyAverages(IReadOnlyCollection<int> bookingIds)
    {
        return Surveys.Where(p => bookingIds.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);
    }
}
