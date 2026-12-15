namespace HotelCRM.BLL.Services;

/// <summary>Report R5: the rows that match the filter and their total line.</summary>
/// <param name="Rows">One row per customer, ordered by Id.</param>
/// <param name="TotalStayCount">Sum of the stays of the rows.</param>
/// <param name="TotalSpent">Sum of the spending of the rows, in VND.</param>
/// <param name="TotalTicketCount">Sum of the tickets of the rows.</param>
/// <param name="TotalComplaintCount">Sum of the complaints of the rows.</param>
/// <param name="TotalSatisfaction">
/// Mean over every completed survey of these customers, not the mean of the row figures, so a customer with more
/// surveys weighs more; null when there is none.
/// </param>
public sealed record CustomerDashboard(
    IReadOnlyList<DashboardRow> Rows,
    int TotalStayCount,
    decimal TotalSpent,
    int TotalTicketCount,
    int TotalComplaintCount,
    decimal? TotalSatisfaction);
