using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Loyalty;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// The point ledger in <c>point_transactions</c>. Lines are only added; the balance is always summed from them, so
/// there is no stored total that could drift away from the lines.
/// </summary>
public sealed class PointTransactionRepository : IPointTransactionRepository
{
    private const string InsertLine = """
        INSERT INTO point_transactions (CustomerId, Points, Reason, BookingId, TicketId, RedemptionId, CreatedAt)
        VALUES ($customerId, $points, $reason, $bookingId, $ticketId, $redemptionId, $createdAt)
        RETURNING Id;
        """;

    // The running balance is a window over the customer's whole ledger in time order (Id breaks ties of the same
    // second), computed before the outer ORDER BY turns the list newest first. So the page can split the rows into
    // pages and every row still shows the balance over all earlier lines (frm205).
    private const string SelectLedger = """
        SELECT Id, CreatedAt, Reason, Points, BookingId, TicketId, RedemptionId,
               SUM(Points) OVER (ORDER BY CreatedAt, Id ROWS UNBOUNDED PRECEDING) AS BalanceAfter
        FROM point_transactions
        WHERE CustomerId = $customerId
        ORDER BY CreatedAt DESC, Id DESC;
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public PointTransactionRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public int Add(PointTransaction transaction)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertLine);
        command.AddParameter("$customerId", transaction.CustomerId);
        command.AddParameter("$points", transaction.Points);
        command.AddParameter("$reason", transaction.Reason.ToString());
        command.AddParameter("$bookingId", transaction.BookingId);
        command.AddParameter("$ticketId", transaction.TicketId);
        command.AddParameter("$redemptionId", transaction.RedemptionId);
        command.AddParameter("$createdAt", transaction.CreatedAt);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            // Usually a unique index: a stay (Q9) or a ticket (Q12) earns its points only once.
            throw new DataAccessException($"Không ghi được giao dịch điểm của khách hàng {transaction.CustomerId}.", exception);
        }
    }

    /// <inheritdoc />
    public int GetBalance(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(
            "SELECT COALESCE(SUM(Points), 0) FROM point_transactions WHERE CustomerId = $customerId;");
        command.AddParameter("$customerId", customerId);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được số dư điểm của khách hàng {customerId}.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<PointLedgerRow> GetLedger(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectLedger);
        command.AddParameter("$customerId", customerId);
        try
        {
            var rows = new List<PointLedgerRow>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new PointLedgerRow(
                    reader.GetInt32("Id"),
                    reader.GetDateTime("CreatedAt"),
                    Enum.Parse<PointReason>(reader.GetString("Reason")),
                    reader.GetInt32("Points"),
                    reader.GetInt32("BalanceAfter"),
                    reader.GetNullableInt32("BookingId"),
                    reader.GetNullableInt32("TicketId"),
                    reader.GetNullableInt32("RedemptionId")));
            }

            return rows;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được sổ điểm của khách hàng {customerId}.", exception);
        }
    }
}
