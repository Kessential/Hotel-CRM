namespace HotelCRM.Domain.Customers.Queries;

/// <summary>
/// One row of the customer list: the customer joined with totals of their stays and point ledger,
/// read in one query so the list does not load each customer's stays separately (no N+1).
/// </summary>
/// <param name="StayCount">Checked-out stays.</param>
/// <param name="TotalSpent">Sum of checked-out stays in VND.</param>
/// <param name="PointBalance">Sum of every ledger line, spent points included.</param>
public sealed record CustomerListRow(
    int Id,
    string FullName,
    string Phone,
    string Email,
    string TierName,
    bool MarketingConsent,
    int StayCount,
    decimal TotalSpent,
    int PointBalance);
