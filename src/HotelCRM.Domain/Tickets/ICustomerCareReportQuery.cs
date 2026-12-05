namespace HotelCRM.Domain.Tickets;

/// <summary>
/// Report queries R1 and R2 over <c>tickets</c> and <c>employees</c> (frm106). Implemented by the DAL
/// (<c>CustomerCareReportQuery</c>). Both take the tickets whose creation day lies from <c>from</c> to <c>to</c>,
/// both days included, and judge lateness at <c>now</c> by Q3: a ticket being handled is late once
/// <c>now</c> is after its deadline, a finished one when its latest resolution came after the deadline. The
/// deadline is the stored <c>DueAt</c>, never computed again from the customer's tier of today.
/// </summary>
public interface ICustomerCareReportQuery
{
    /// <summary>
    /// R1: one line per agent (role Agent), by department name then name. A locked agent is listed only when a
    /// ticket of the range is assigned to them; an active agent always is, with zeros. One query.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<AgentPerformanceRow> GetAgentPerformance(DateTime from, DateTime to, DateTime now);

    /// <summary>R2: the four group counts per type, month of creation and customer. One query.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<TicketSlaCount> GetSlaCounts(DateTime from, DateTime to, DateTime now);
}
