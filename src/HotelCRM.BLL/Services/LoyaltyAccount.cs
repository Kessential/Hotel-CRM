using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.BLL.Services;

/// <summary>What the detail page of frm205 shows about one customer.</summary>
/// <param name="Customer">The customer, with the tier and the lifetime points (Q9).</param>
/// <param name="Balance">Points that can be spent: the sum of every ledger line.</param>
/// <param name="Ledger">Ledger lines, newest first, each with the balance right after it.</param>
/// <param name="Redemptions">Redemptions, newest first.</param>
public sealed record LoyaltyAccount(
    Customer Customer,
    int Balance,
    IReadOnlyList<PointLedgerRow> Ledger,
    IReadOnlyList<RedemptionRow> Redemptions);
