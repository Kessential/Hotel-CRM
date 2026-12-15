using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Writes and reads the contact history in <c>interactions</c>. Rows are only added, never changed: the history
/// is a record of what happened (F5.2.5, L3, Q12).
/// </summary>
public sealed class InteractionRepository : IInteractionRepository
{
    private const string InsertInteraction = """
        INSERT INTO interactions (CustomerId, OccurredAt, Channel, Summary, EmployeeId, TicketId)
        VALUES ($customerId, $occurredAt, $channel, $summary, $employeeId, $ticketId)
        RETURNING Id;
        """;

    // Id after the time keeps two rows of the same second in the order they were written.
    private const string SelectByCustomer = """
        SELECT Id, CustomerId, OccurredAt, Channel, Summary, EmployeeId, TicketId
        FROM interactions
        WHERE CustomerId = $customerId
        ORDER BY OccurredAt DESC, Id DESC;
        """;

    private const string SelectExistsForCustomer =
        "SELECT EXISTS (SELECT 1 FROM interactions WHERE CustomerId = $customerId);";

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public InteractionRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public int Add(Interaction interaction)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertInteraction);
        command.AddParameter("$customerId", interaction.CustomerId);
        command.AddParameter("$occurredAt", interaction.OccurredAt);
        command.AddParameter("$channel", interaction.Channel.ToString());
        command.AddParameter("$summary", interaction.Summary);
        command.AddParameter("$employeeId", interaction.EmployeeId);
        command.AddParameter("$ticketId", interaction.TicketId);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lưu được tương tác với khách hàng.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<Interaction> GetByCustomer(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectByCustomer);
        command.AddParameter("$customerId", customerId);
        try
        {
            var interactions = new List<Interaction>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                // The constructor only checks the row itself (summary, channel and employee agree), which the
                // CHECK of the table already guarantees; there is no rule across objects to skip, so no Restore.
                interactions.Add(new Interaction(
                    reader.GetInt32("Id"),
                    reader.GetInt32("CustomerId"),
                    Enum.Parse<ContactChannel>(reader.GetString("Channel")),
                    reader.GetString("Summary"),
                    reader.GetDateTime("OccurredAt"),
                    reader.GetNullableInt32("EmployeeId"),
                    reader.GetNullableInt32("TicketId")));
            }

            return interactions;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được tương tác của khách hàng {customerId}.", exception);
        }
    }

    /// <inheritdoc />
    public bool HasAnyForCustomer(int customerId)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectExistsForCustomer);
        command.AddParameter("$customerId", customerId);
        try
        {
            return Convert.ToInt32(command.ExecuteScalar()) == 1;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không đọc được tương tác của khách hàng {customerId}.", exception);
        }
    }
}
