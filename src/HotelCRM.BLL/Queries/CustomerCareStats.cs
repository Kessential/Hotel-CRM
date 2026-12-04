using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Surveys;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Queries;

/// <summary>
/// Gives the 360 dashboard of the customer subsystem its customer care figures (L6). Built on the ticket and
/// survey repositories only. Every method is one query for the whole list; none opens a transaction.
/// </summary>
public sealed class CustomerCareStats : ICustomerCareStats
{
    private readonly ITicketRepository _tickets;
    private readonly ISurveyRepository _surveys;

    /// <summary>Creates the statistics object on the request's ticket and survey repositories.</summary>
    public CustomerCareStats(ITicketRepository tickets, ISurveyRepository surveys)
    {
        _tickets = tickets;
        _surveys = surveys;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, TicketCounts> GetTicketCounts(IReadOnlyCollection<int> customerIds)
    {
        // The repository returns an empty result for an empty id list without querying.
        return _tickets.CountByCustomer(customerIds);
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<int, decimal> GetSurveyAverages(IReadOnlyCollection<int> bookingIds)
    {
        return _surveys.GetAverageScoresByBooking(bookingIds);
    }
}
