namespace HotelCRM.Business.Reporting;

/// <summary>R5: rows per customer and the total line.</summary>
/// <param name="Rows">One row per customer.</param>
/// <param name="TotalStays">Sum of the stay counts.</param>
/// <param name="TotalSpent">Sum of the spending.</param>
/// <param name="TotalTickets">Sum of the ticket counts.</param>
/// <param name="TotalComplaints">Sum of the complaint counts.</param>
/// <param name="OverallSatisfaction">
/// Mean over every completed survey, not the mean of the rows, so a customer with many surveys weighs more.
/// Null when there is no survey at all.
/// </param>
public sealed record Dashboard360(
    IReadOnlyList<Customer360Row> Rows,
    int TotalStays,
    decimal TotalSpent,
    int TotalTickets,
    int TotalComplaints,
    decimal? OverallSatisfaction);
