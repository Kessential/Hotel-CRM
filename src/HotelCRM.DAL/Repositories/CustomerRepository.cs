using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads customers from <c>customers</c>. <see cref="Customer.LifetimePoints"/> is not a column (Q9,
/// <c>07</c> 4.1): each row sums the customer's Stay and Goodwill ledger lines in a subquery of the same
/// statement, so a list of customers never needs one query per customer.
/// </summary>
public sealed class CustomerRepository : ICustomerRepository
{
    // The subquery uses the index on point_transactions.CustomerId. Redemption lines are left out: points spent
    // on rewards do not lower the lifetime points, so the tier never goes down.
    private const string SelectCustomer = """
        SELECT c.Id, c.FullName, c.Phone, c.Email, c.IdentityNumber, c.Nationality, c.DateOfBirth,
               c.MarketingConsent, c.Tier, c.Notes, c.CreatedAt,
               (SELECT COALESCE(SUM(p.Points), 0)
                FROM point_transactions p
                WHERE p.CustomerId = c.Id AND p.Reason IN ($stay, $goodwill)) AS LifetimePoints
        FROM customers c
        """;

    // Name, phone or email contains the keyword. LIKE ignores case for A–Z only, not for Vietnamese letters
    // such as "Đ"/"đ"; phone and email are plain ASCII, so those searches are fully case-insensitive.
    private const string WhereMatches = """
         WHERE c.FullName LIKE $pattern ESCAPE '\' OR c.Phone LIKE $pattern ESCAPE '\' OR c.Email LIKE $pattern ESCAPE '\'
        """;

    private readonly UnitOfWork _unitOfWork;

    /// <summary>Creates the repository on the request's unit of work.</summary>
    public CustomerRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public Customer? FindById(int id)
    {
        using SqliteCommand command = CreateSelect(" WHERE c.Id = $id;");
        command.AddParameter("$id", id);
        return ReadCustomers(command).SingleOrDefault();
    }

    /// <inheritdoc />
    public IReadOnlyList<Customer> FindByIds(IReadOnlyCollection<int> ids)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        using SqliteCommand command = CreateSelect(" WHERE c.Id IN (SELECT value FROM json_each($ids)) ORDER BY c.Id;");
        command.AddIdList("$ids", ids);
        return ReadCustomers(command);
    }

    /// <inheritdoc />
    public IReadOnlyList<Customer> Search(string keyword, int limit)
    {
        // Id after the name keeps the order the same between two calls when two customers share a name.
        using SqliteCommand command = CreateSelect(WhereMatches + " ORDER BY c.FullName, c.Id LIMIT $limit;");
        command.AddContainsPattern("$pattern", keyword);
        command.AddParameter("$limit", limit);
        return ReadCustomers(command);
    }

    /// <inheritdoc />
    public IReadOnlyList<int> FindIds(string keyword)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand("SELECT c.Id FROM customers c" + WhereMatches + " ORDER BY c.Id;");
        command.AddContainsPattern("$pattern", keyword);
        try
        {
            var ids = new List<int>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                ids.Add(reader.GetInt32("Id"));
            }

            return ids;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu khách hàng.", exception);
        }
    }

    // Only constant SQL is appended to SelectCustomer; every value goes in a $parameter.
    private SqliteCommand CreateSelect(string condition)
    {
        SqliteCommand command = _unitOfWork.CreateCommand(SelectCustomer + condition);
        command.AddParameter("$stay", nameof(PointReason.Stay));
        command.AddParameter("$goodwill", nameof(PointReason.Goodwill));
        return command;
    }

    private static List<Customer> ReadCustomers(SqliteCommand command)
    {
        try
        {
            var customers = new List<Customer>();
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                customers.Add(Map(reader));
            }

            return customers;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu khách hàng.", exception);
        }
    }

    private static Customer Map(SqliteDataReader reader)
    {
        return Customer.Restore(
            reader.GetInt32("Id"),
            reader.GetString("FullName"),
            reader.GetString("Phone"),
            reader.GetString("Email"),
            reader.GetString("IdentityNumber"),
            reader.GetString("Nationality"),
            reader.GetNullableDate("DateOfBirth"),
            reader.GetInt32("MarketingConsent") == 1,
            reader.GetString("Notes"),
            MembershipTier.FromName(reader.GetString("Tier")),
            reader.GetInt32("LifetimePoints"),
            reader.GetDateTime("CreatedAt"));
    }
}
