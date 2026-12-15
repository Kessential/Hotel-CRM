namespace HotelCRM.Domain.Loyalty;

/// <summary>
/// One line of a customer's point ledger as the "Sổ điểm" tabs of frm201 and frm205 show it. Exactly one of the three
/// links is set, the one its reason needs; a refund is a positive <see cref="PointReason.Redemption"/> line.
/// </summary>
/// <param name="Id">Ledger line Id.</param>
/// <param name="CreatedAt">When the line was written.</param>
/// <param name="Reason">Why the points changed.</param>
/// <param name="Points">Points added (positive) or spent (negative).</param>
/// <param name="BalanceAfter">Balance of the whole ledger right after this line, counted over every earlier line.</param>
/// <param name="BookingId">Booking of a <see cref="PointReason.Stay"/> line.</param>
/// <param name="TicketId">Ticket of a <see cref="PointReason.Goodwill"/> line.</param>
/// <param name="RedemptionId">Redemption of a <see cref="PointReason.Redemption"/> line.</param>
public sealed record PointLedgerRow(
    int Id,
    DateTime CreatedAt,
    PointReason Reason,
    int Points,
    int BalanceAfter,
    int? BookingId,
    int? TicketId,
    int? RedemptionId);
