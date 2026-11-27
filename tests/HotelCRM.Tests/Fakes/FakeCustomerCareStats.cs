using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Hand-written stand-in for TV1's <c>CustomerCareStats</c>. A test declares the ticket counts of some customers
/// and the survey averages of some bookings; the fake also counts calls, to check the dashboard asks in batches.
/// </summary>
internal sealed class FakeCustomerCareStats : ICustomerCareStats
{
    private readonly Dictionary<int, TicketCounts> _tickets = new();
    private readonly Dictionary<int, decimal> _surveys = new();

    /// <summary>Number of calls to <see cref="GetTicketCounts"/>.</summary>
    public int TicketCalls { get; private set; }

    /// <summary>Number of calls to <see cref="GetSurveyAverages"/>.</summary>
    public int SurveyCalls { get; private set; }

    /// <summary>Declares the tickets of a customer.</summary>
    public void SetTickets(int customerId, int total, int complaints)
    {
        _tickets[customerId] = new TicketCounts(total, complaints);
    }

    /// <summary>Declares the completed survey of a booking with its average score.</summary>
    public void SetSurvey(int bookingId, decimal average)
    {
        _surveys[bookingId] = average;
    }

    public IReadOnlyDictionary<int, TicketCounts> GetTicketCounts(IReadOnlyCollection<int> customerIds)
    {
        TicketCalls++;
        return _tickets.Where(p => customerIds.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);
    }

    public IReadOnlyDictionary<int, decimal> GetSurveyAverages(IReadOnlyCollection<int> bookingIds)
    {
        SurveyCalls++;
        return _surveys.Where(p => bookingIds.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);
    }
}
