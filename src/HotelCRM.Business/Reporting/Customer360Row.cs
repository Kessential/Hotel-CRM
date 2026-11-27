namespace HotelCRM.Business.Reporting;

/// <summary>R5 row of one customer (definitions in <c>10-kiem-thu.md</c> section 5.1).</summary>
/// <param name="AverageSatisfaction">Mean of the customer's survey averages; null when no survey was completed.</param>
public sealed record Customer360Row(
    int CustomerId,
    string FullName,
    string TierName,
    int StayCount,
    decimal TotalSpent,
    int TicketCount,
    int ComplaintCount,
    decimal? AverageSatisfaction);
