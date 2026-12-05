namespace HotelCRM.Domain.Customers;

/// <summary>
/// Report queries over customers, bookings and the point ledger (R3, and TV2's part of R5). Implemented by the
/// DAL (<c>CustomerReportQuery</c>). Every figure counts only checked-out bookings at the price fixed at booking time
/// (<c>10-kiem-thu.md</c> section 5.1).
/// </summary>
public interface ICustomerReportQuery
{
    /// <summary>
    /// R3: one row per tier, from the lowest (Standard) to the highest (VIP). <paramref name="from"/> and
    /// <paramref name="to"/> are days, both included, and limit spending and points, not the customer count; null
    /// means no bound.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<TierReportRow> GetTierReport(DateTime? from, DateTime? to);

    /// <summary>
    /// R5, TV2's columns: every customer matching the filter, ordered by Id, customers without a stay included with
    /// zeros. <paramref name="keyword"/> matches name, phone or email (null or blank: any); <paramref name="tierName"/>
    /// is one tier name (null: every tier). Not paged: the total row and the Excel file need every row.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<CustomerSpendingRow> GetCustomerSpending(string? keyword, string? tierName);

    /// <summary>
    /// R5: every checked-out booking with its customer, ordered by Id. The dashboard asks the survey scores by
    /// booking (L6), so it needs to know whose each booking is.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<CheckedOutBookingRow> GetCheckedOutBookings();
}
