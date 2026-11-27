using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Domain.Customers.Queries;

/// <summary>One line of the point ledger with the running balance after it (tab "Giao dịch điểm").</summary>
/// <param name="Points">Positive when earned or refunded, negative when spent.</param>
/// <param name="BalanceAfter">Balance once this line is applied, in date order.</param>
/// <param name="Reference">What caused the line, e.g. the booking or redemption code.</param>
public sealed record PointLedgerRow(
    DateTime CreatedAt,
    PointReason Reason,
    int Points,
    int BalanceAfter,
    string Reference);
