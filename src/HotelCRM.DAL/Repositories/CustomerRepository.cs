using System.Globalization;
using System.Text;
using System.Text.Json;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;
using Microsoft.Data.Sqlite;

namespace HotelCRM.DAL.Repositories;

/// <summary>
/// Reads and writes customers in <c>customers</c>. <see cref="Customer.LifetimePoints"/> is not a column (Q9,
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

    // Filter bar of frm201. Each condition is switched off by a NULL (or 0) parameter, so the text of the
    // statement is the same for every filter and no value is written into it. The keyword also matches the
    // identity number here: the receptionist often has only the ID card in hand. The name is compared without
    // accents or case (hc_fold, registered by SearchPage), so "do minh" finds "Đỗ Minh".
    private const string WhereFilter = """
         WHERE ($pattern IS NULL OR hc_fold(c.FullName) LIKE hc_fold($pattern) ESCAPE '\' OR c.Phone LIKE $pattern ESCAPE '\'
                OR c.Email LIKE $pattern ESCAPE '\' OR c.IdentityNumber LIKE $pattern ESCAPE '\')
           AND ($tier IS NULL OR c.Tier = $tier)
           AND ($nationality IS NULL OR c.Nationality = $nationality)
           AND ($consentOnly = 0 OR c.MarketingConsent = 1)
        """;

    // Rank of the tier = its position in the ladder sent as $tierLadder (["Standard", "Silver", ...]), so sorting
    // by tier follows the ladder of MembershipTier instead of the alphabet and no tier name is written here.
    private const string SelectRows = """
        SELECT c.Id, c.FullName, c.Phone, c.Email, c.Nationality, c.Tier, c.MarketingConsent,
               (SELECT CAST(l.key AS INTEGER) FROM json_each($tierLadder) l WHERE l.value = c.Tier) AS TierRank
        FROM customers c
        """;

    // Allow-list of sort keys (property names of CustomerRow) to SQL; any other key sorts by Id.
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(CustomerRow.Id)] = "c.Id",
        [nameof(CustomerRow.FullName)] = "c.FullName",
        [nameof(CustomerRow.Phone)] = "c.Phone",
        [nameof(CustomerRow.Email)] = "c.Email",
        [nameof(CustomerRow.Nationality)] = "c.Nationality",
        [nameof(CustomerRow.TierName)] = "TierRank",
        [nameof(CustomerRow.MarketingConsent)] = "c.MarketingConsent",
    };

    // Email is compared without case (Q7: "An@Gmail.com" is the same mailbox as "an@gmail.com"). The customer's
    // own Id is left out; a new customer has Id 0, which no row has.
    private const string SelectDuplicates = """
        SELECT EXISTS (SELECT 1 FROM customers WHERE Phone = $phone AND Id <> $id) AS PhoneTaken,
               EXISTS (SELECT 1 FROM customers WHERE lower(Email) = lower($email) AND Id <> $id) AS EmailTaken,
               EXISTS (SELECT 1 FROM customers WHERE IdentityNumber = $identityNumber AND Id <> $id) AS IdentityTaken;
        """;

    private const string InsertCustomer = """
        INSERT INTO customers (FullName, Phone, Email, IdentityNumber, Nationality, DateOfBirth, MarketingConsent,
                               Tier, Notes, CreatedAt)
        VALUES ($fullName, $phone, $email, $identityNumber, $nationality, $dateOfBirth, $marketingConsent,
                $tier, $notes, $createdAt)
        RETURNING Id;
        """;

    // CreatedAt never changes. Tier is written with the profile: EarnPoints may have raised it (Q9).
    private const string UpdateCustomer = """
        UPDATE customers
        SET FullName = $fullName, Phone = $phone, Email = $email, IdentityNumber = $identityNumber,
            Nationality = $nationality, DateOfBirth = $dateOfBirth, MarketingConsent = $marketingConsent,
            Tier = $tier, Notes = $notes
        WHERE Id = $id;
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

    /// <inheritdoc />
    public PagedResult<CustomerRow> SearchPage(CustomerFilter filter, PageRequest page)
    {
        // Two statements, one for the total and one for the page: the total must count every match, and a
        // COUNT(*) OVER () in the page query would be lost when the page is past the end.
        using SqliteCommand count = _unitOfWork.CreateCommand("SELECT COUNT(*) FROM customers c" + WhereFilter + ";");
        AddFilter(count, filter);
        // The function belongs to the connection, which both statements share; registering it again replaces it.
        count.Connection!.CreateFunction<string?, string?>("hc_fold", Fold, isDeterministic: true);

        string sortColumn = page.Sort is not null && SortColumns.TryGetValue(page.Sort, out string? column)
            ? column
            : "c.Id";
        string direction = page.Descending ? "DESC" : "ASC";
        // sortColumn and direction come from the allow-list above, never from the request text.
        using SqliteCommand select = _unitOfWork.CreateCommand(
            SelectRows + WhereFilter + $" ORDER BY {sortColumn} {direction}, c.Id LIMIT $size OFFSET $skip;");
        AddFilter(select, filter);
        select.AddParameter("$tierLadder", TierLadder());
        select.AddParameter("$size", page.Size);
        select.AddParameter("$skip", page.Skip);

        try
        {
            int total = Convert.ToInt32(count.ExecuteScalar());
            var rows = new List<CustomerRow>();
            using SqliteDataReader reader = select.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new CustomerRow(
                    reader.GetInt32("Id"),
                    reader.GetString("FullName"),
                    reader.GetString("Phone"),
                    reader.GetString("Email"),
                    reader.GetString("Nationality"),
                    reader.GetString("Tier"),
                    reader.GetInt32("MarketingConsent") == 1));
            }

            return new PagedResult<CustomerRow>(rows, total, page);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được danh sách khách hàng.", exception);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerSegmentSource> GetSegmentSources()
    {
        // LEFT JOIN so that a customer who never stayed still has one row (CheckedOutAt NULL) and is not lost: some
        // segments (birthday, VIP) do not need any stay. Rows come grouped by customer.
        using SqliteCommand command = _unitOfWork.CreateCommand("""
            SELECT c.Id, c.FullName, c.Tier, c.DateOfBirth, c.MarketingConsent, b.CheckedOutAt
            FROM customers c
            LEFT JOIN bookings b ON b.CustomerId = c.Id AND b.Status = $checkedOut
            ORDER BY c.Id, b.CheckedOutAt;
            """);
        command.AddParameter("$checkedOut", nameof(BookingStatus.CheckedOut));
        try
        {
            var sources = new List<CustomerSegmentSource>();
            List<DateTime>? checkOuts = null;
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                int id = reader.GetInt32("Id");
                if (sources.Count == 0 || sources[^1].CustomerId != id)
                {
                    // The record keeps this list; the next rows of the same customer fill it.
                    checkOuts = new List<DateTime>();
                    sources.Add(new CustomerSegmentSource(
                        id,
                        reader.GetString("FullName"),
                        MembershipTier.FromName(reader.GetString("Tier")),
                        reader.GetNullableDate("DateOfBirth"),
                        reader.GetInt32("MarketingConsent") == 1,
                        checkOuts));
                }

                if (reader.GetNullableDateTime("CheckedOutAt") is { } checkedOutAt)
                {
                    checkOuts!.Add(checkedOutAt);
                }
            }

            return sources;
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu phân khúc khách hàng.", exception);
        }
    }

    /// <inheritdoc />
    public CustomerDuplicates FindDuplicates(Customer customer)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(SelectDuplicates);
        command.AddParameter("$id", customer.Id);
        command.AddParameter("$phone", customer.Phone);
        command.AddParameter("$email", customer.Email);
        command.AddParameter("$identityNumber", customer.IdentityNumber);
        try
        {
            using SqliteDataReader reader = command.ExecuteReader();
            reader.Read();
            return new CustomerDuplicates(
                reader.GetInt32("PhoneTaken") == 1,
                reader.GetInt32("EmailTaken") == 1,
                reader.GetInt32("IdentityTaken") == 1);
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không đọc được dữ liệu khách hàng.", exception);
        }
    }

    /// <inheritdoc />
    public int Add(Customer customer)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(InsertCustomer);
        AddProfile(command, customer);
        command.AddParameter("$createdAt", customer.CreatedAt);
        try
        {
            // RETURNING Id gives the number SQLite chose in the same statement (no second query).
            return Convert.ToInt32(command.ExecuteScalar());
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException("Không lưu được khách hàng mới.", exception);
        }
    }

    /// <inheritdoc />
    public void Update(Customer customer)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand(UpdateCustomer);
        command.AddParameter("$id", customer.Id);
        AddProfile(command, customer);
        try
        {
            // No "0 rows" check: the service loaded this customer in the same transaction.
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            throw new DataAccessException($"Không lưu được khách hàng {customer.Id}.", exception);
        }
    }

    /// <inheritdoc />
    public void Delete(int id)
    {
        using SqliteCommand command = _unitOfWork.CreateCommand("DELETE FROM customers WHERE Id = $id;");
        command.AddParameter("$id", id);
        try
        {
            command.ExecuteNonQuery();
        }
        catch (SqliteException exception)
        {
            // Normally a RESTRICT foreign key: Q13 in Customer should have stopped the delete before this.
            throw new DataAccessException($"Không xóa được khách hàng {id}.", exception);
        }
    }

    // "Đỗ Minh" -> "do minh". Decomposing (FormD) splits an accented letter into the letter and its marks, which are
    // then dropped; "đ" is a letter of its own and does not split, so it is replaced by hand.
    private static string? Fold(string? text)
    {
        if (text is null)
        {
            return null;
        }

        IEnumerable<char> letters = text.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return string.Concat(letters).ToLowerInvariant().Replace('đ', 'd');
    }

    // Blank text means "no condition" (NULL), so the page does not have to tell empty boxes from missing ones.
    private static void AddFilter(SqliteCommand command, CustomerFilter filter)
    {
        if (string.IsNullOrWhiteSpace(filter.Keyword))
        {
            command.AddParameter("$pattern", null);
        }
        else
        {
            command.AddContainsPattern("$pattern", filter.Keyword);
        }

        command.AddParameter("$tier", string.IsNullOrWhiteSpace(filter.TierName) ? null : filter.TierName.Trim());
        command.AddParameter("$nationality", string.IsNullOrWhiteSpace(filter.Nationality) ? null : filter.Nationality.Trim());
        command.AddParameter("$consentOnly", filter.ConsentOnly ? 1 : 0);
    }

    // The fields Add and Update both write. DateOfBirth is a date-only column ('yyyy-MM-dd', 06-erd.md 3.1).
    private static void AddProfile(SqliteCommand command, Customer customer)
    {
        command.AddParameter("$fullName", customer.FullName);
        command.AddParameter("$phone", customer.Phone);
        command.AddParameter("$email", customer.Email);
        command.AddParameter("$identityNumber", customer.IdentityNumber);
        command.AddParameter("$nationality", customer.Nationality);
        command.AddDateParameter("$dateOfBirth", customer.DateOfBirth);
        command.AddParameter("$marketingConsent", customer.MarketingConsent ? 1 : 0);
        command.AddParameter("$tier", customer.Tier.Name);
        command.AddParameter("$notes", customer.Notes);
    }

    // ["Standard", "Silver", "Gold", "VIP"], walked from the lowest tier with Next(), as MembershipTier.FromName does.
    private static string TierLadder()
    {
        var names = new List<string>();
        for (MembershipTier? tier = new StandardTier(); tier is not null; tier = tier.Next())
        {
            names.Add(tier.Name);
        }

        return JsonSerializer.Serialize(names);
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
