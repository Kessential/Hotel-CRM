namespace HotelCRM.Domain.Customers.Queries;

/// <summary>R3: one tier with its customers' totals. Spending counts checked-out stays only, at the fixed rate.</summary>
/// <param name="TierName">Stored tier name (Standard, Silver, Gold, VIP).</param>
/// <param name="PointsEarned">Points added by stays and goodwill.</param>
/// <param name="PointsRedeemed">Points spent on rewards, net of refunds, as a positive number.</param>
public sealed record TierReportRow(string TierName, int CustomerCount, decimal TotalSpent, int PointsEarned, int PointsRedeemed);
