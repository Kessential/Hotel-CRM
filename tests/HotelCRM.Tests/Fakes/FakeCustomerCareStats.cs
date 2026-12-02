using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Hand-written stand-in for the ticket and survey figures of the 360 dashboard (TC2-13, until TV1's
/// CustomerCareStats is ready). A test declares the figures of each customer and booking; like the real
/// class, the fake answers only for the ids it is asked about and leaves out the ones it has no figure for.
/// </summary>
internal sealed class FakeCustomerCareStats : ICustomerCareStats
{
    private readonly Dictionary<int, TicketCounts> _ticketCounts = new();
    private readonly Dictionary<int, decimal> _surveyAverages = new();

    /// <summary>Declares the ticket figures of a customer.</summary>
    public void SetTicketCounts(int customerId, int total, int complaints)
    {
        _ticketCounts[customerId] = new TicketCounts(total, complaints);
    }

    /// <summary>Declares the average score of the completed survey of a booking.</summary>
    public void SetSurveyAverage(int bookingId, decimal average)
    {
        _surveyAverages[bookingId] = average;
    }

    public IReadOnlyDictionary<int, TicketCounts> GetTicketCounts(IReadOnlyCollection<int> customerIds)
    {
        return customerIds
            .Distinct()
            .Where(_ticketCounts.ContainsKey)
            .ToDictionary(id => id, id => _ticketCounts[id]);
    }

    public IReadOnlyDictionary<int, decimal> GetSurveyAverages(IReadOnlyCollection<int> bookingIds)
    {
        return bookingIds
            .Distinct()
            .Where(_surveyAverages.ContainsKey)
            .ToDictionary(id => id, id => _surveyAverages[id]);
    }
}
