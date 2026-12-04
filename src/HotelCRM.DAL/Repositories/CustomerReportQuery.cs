using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Loyalty;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Report queries R3 and TV2's part of R5, each in one statement. Spending is always nights x RatePerNight (the
/// price fixed at booking) of checked-out bookings only (<c>10-kiem-thu.md</c> 5.1, 5.4).
/// </summary>
public sealed class CustomerReportQuery : ICustomerReportQuery
{
    // Spending and points are summed per customer first (the two CTEs), then joined to the customers. Joining
    // bookings and ledger lines straight to the customers would repeat every booking once per ledger line of the
    // same customer and multiply the sums. The date range is on the check-out day of the booking and on the day of
    // the ledger line; date() drops the time, so the last day of the range is included whole.
    private const string SelectTierReport = """
        WITH spending AS (
            SELECT b.CustomerId,
                   SUM(b.RatePerNight * CAST(julianday(b.CheckOutDate) - julianday(b.CheckInDate) AS INTEGER)) AS Spent
            FROM bookings b
            WHERE b.Status = $checkedOut
              AND ($from IS NULL OR date(b.CheckedOutAt) >= $from)
              AND ($to IS NULL OR date(b.CheckedOutAt) <= $to)
            GROUP BY b.CustomerId),
        points AS (
            SELECT p.CustomerId,
                   SUM(CASE WHEN p.Reason IN ($stay, $goodwill) THEN p.Points ELSE 0 END) AS Earned,
                   -SUM(CASE WHEN p.Reason = $redemption THEN p.Points ELSE 0 END) AS Redeemed
            FROM point_transactions p
            WHERE ($from IS NULL OR date(p.CreatedAt) >= $from)
              AND ($to IS NULL OR date(p.CreatedAt) <= $to)
            GROUP BY p.CustomerId)
        SELECT c.Tier, COUNT(*) AS CustomerCount,
               COALESCE(SUM(s.Spent), 0) AS TotalSpent,
               COALESCE(SUM(t.Earned), 0) AS PointsEarned,
               COALESCE(SUM(t.Redeemed), 0) AS PointsRedeemed
        FROM customers c
        LEFT JOIN spending s ON s.CustomerId = c.Id
        LEFT JOIN points t ON t.CustomerId = c.Id
        GROUP BY c.Tier;
        """;

    // LEFT JOIN with the status in the ON clause: a customer with no checked-out booking keeps one row, and
    // COUNT(b.Id) counts 0 for it (5.4: "KH3 phải có dòng toàn số 0").
    private const string SelectCustomerSpending = """
        SELECT c.Id, c.FullName, c.Tier, COUNT(b.Id) AS StayCount,
               COALESCE(SUM(b.RatePerNight * CAST(julianday(b.CheckOutDate) - julianday(b.CheckInDate) AS INTEGER)), 0)
                   AS TotalSpent
        FROM customers c
        LEFT JOIN bookings b ON b.CustomerId = c.Id AND b.Status = $checkedOut
        WHERE ($pattern IS NULL OR c.FullName LIKE $pattern ESCAPE '\' OR c.Phone LIKE $pattern ESCAPE '\'
               OR c.Email LIKE $pattern ESCAPE '\')
          AND ($tier IS NULL OR c.Tier = $tier)
        GROUP BY c.Id
        ORDER BY c.Id;
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the query on the request's unit of work.</summary>
    public CustomerReportQuery(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public IReadOnlyList<TierReportRow> GetTierReport(DateTime? from, DateTime? to)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectTierReport);
        command.AddParameter("$checkedOut", nameof(BookingStatus.CheckedOut));
        command.AddParameter("$stay", nameof(PointReason.Stay));
        command.AddParameter("$goodwill", nameof(PointReason.Goodwill));
        command.AddParameter("$redemption", nameof(PointReason.Redemption));
        command.AddDateParameter("$from", from);
        command.AddDateParameter("$to", to);
        try
        {
            var byTier = new Dictionary<string, TierReportRow>();
            using (SqliteDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    string tier = reader.GetString("Tier");
                    byTier[tier] = new TierReportRow(
                        tier,
                        reader.GetInt32("CustomerCount"),
                        reader.GetInt64(reader.GetOrdinal("TotalSpent")),
                        reader.GetInt32("PointsEarned"),
                        reader.GetInt32("PointsRedeemed"));
                }
            }

            // GROUP BY gives only the tiers that have customers; the report shows the whole ladder, in its order.
            var rows = new List<TierReportRow>();
            for (MembershipTier? tier = new StandardTier(); tier is not null; tier = tier.Next())
            {
                rows.Add(byTier.GetValueOrDefault(tier.Name) ?? new TierReportRow(tier.Name, 0, 0m, 0, 0));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lập được báo cáo khách theo hạng.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerSpendingRow> GetCustomerSpending(string? keyword, string? tierName)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectCustomerSpending);
        command.AddParameter("$checkedOut", nameof(BookingStatus.CheckedOut));
        if (string.IsNullOrWhiteSpace(keyword))
        {
            command.AddParameter("$pattern", null);
        }
        else
        {
            command.AddContainsPattern("$pattern", keyword);
        }

        command.AddParameter("$tier", string.IsNullOrWhiteSpace(tierName) ? null : tierName.Trim());
        try
        {
            var rows = new List<CustomerSpendingRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new CustomerSpendingRow(
                    reader.GetInt32("Id"),
                    reader.GetString("FullName"),
                    reader.GetString("Tier"),
                    reader.GetInt32("StayCount"),
                    reader.GetInt64(reader.GetOrdinal("TotalSpent"))));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lập được bảng tổng hợp khách hàng 360.", exception);
        }
    }
}
