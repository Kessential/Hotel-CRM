using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Short checks, on a temporary database, of the list queries of frm103 and frm001 in
/// <see cref="TicketRepository"/>; not one of the four integration cases of PLAN 5.8.
/// <para>
/// Tickets (number: kind, customer, priority, state, agent, created, due):
/// 9001 complaint, 9001, High, Resolved, An, 01/11, 01/11 18:00 (resolved in time);
/// 9002 repair, 9001, Medium, Closed, An, 05/11, 05/11 21:00 (in time);
/// 9003 complaint, 9002, Medium, Closed, An, 02/11, 03/11 09:00 (in time);
/// 9004 service, 9002, Low, Open, none, 06/11, 06/11 17:00;
/// 9005 complaint, 9003, Medium, Open, none, 07/11, 08/11 09:00;
/// 9006 service, 9005, Low, Closed, An, 08/11, 08/11 17:00 (in time);
/// 9007 complaint, 9003, Urgent, Resolved, Bình, 03/11, 03/11 15:00 (resolved at 18:00, late);
/// 9008 service "Giảm 100% phí", 9001, High, InProgress, An, 04/11, 09/11 09:00.
/// At 08/11 12:00 the late ones are 9004, 9005 and 9007.
/// </para>
/// </summary>
public class TicketListRepositoryTests
{
    private static readonly DateTime Now = new(2026, 11, 8, 12, 0, 0);

    public static TheoryData<string, TicketFilter, int[]> Filters() => new()
    {
        { "none: newest first", new TicketFilter(), [9006, 9005, 9004, 9002, 9008, 9007, 9003, 9001] },
        { "state", new TicketFilter(StateName: "Closed"), [9006, 9002, 9003] },
        { "unfinished", new TicketFilter(ActiveOnly: true), [9005, 9004, 9008] },
        { "priority", new TicketFilter(Priority: TicketPriority.High), [9008, 9001] },
        { "kind", new TicketFilter(TypeKey: "Complaint"), [9005, 9007, 9003, 9001] },
        { "agent", new TicketFilter(AgentId: 5), [9007] },
        { "unassigned", new TicketFilter(UnassignedOnly: true), [9005, 9004] },
        { "days included", new TicketFilter(From: new DateTime(2026, 11, 3), To: new DateTime(2026, 11, 5)), [9002, 9008, 9007] },
        { "last possible day", new TicketFilter(From: new DateTime(2026, 11, 8), To: DateTime.MaxValue), [9006] },
        { "number", new TicketFilter(Keyword: " 9003 "), [9003] },
        { "title", new TicketFilter(Keyword: "khăn"), [9004] },
        { "percent sign is text", new TicketFilter(Keyword: "0%"), [9008] },
        { "nothing found", new TicketFilter(Keyword: "không có"), [] },
        { "late", new TicketFilter(OverdueOnly: true), [9005, 9004, 9007] },
        { "two together", new TicketFilter(ActiveOnly: true, AgentId: 4), [9008] },
    };

    [Theory]
    [MemberData(nameof(Filters))]
    public void Search_Filter_ReturnsTheMatchingTickets(string rule, TicketFilter filter, int[] expected)
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        TicketSearchResult<TicketMatch> result = Repository(unitOfWork).Search(filter, [], Now, new PageRequest(1));

        // Assert
        Assert.True(expected.SequenceEqual(Ids(result)), $"{rule}: {string.Join(", ", Ids(result))}");
        Assert.Equal(expected.Length, result.Rows.TotalCount);
    }

    [Fact]
    public void Search_OnTheDeadlineExactly_IsNotLate()
    {
        // Arrange: now is the deadline of the open 9005 (08/11 09:00), and 9001 is made resolved exactly on its
        // own deadline (Q3: on time). Left late: 9004 and 9007.
        using var database = NewDatabase();
        CustomerCareTestRows.Run(database, "UPDATE tickets SET ResolvedAt = DueAt WHERE Id = 9001;");
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        TicketSearchResult<TicketMatch> result = Repository(unitOfWork).Search(
            new TicketFilter(OverdueOnly: true), [], new DateTime(2026, 11, 8, 9, 0, 0), new PageRequest(1));

        // Assert
        Assert.Equal(new[] { 9004, 9007 }, Ids(result));
        Assert.Equal(2, result.OverdueCount);
    }

    [Fact]
    public void Search_KeywordWithCustomers_FindsTheirTicketsToo()
    {
        // Arrange: no title or number contains the keyword; the caller matched customer 9003.
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        TicketSearchResult<TicketMatch> result =
            Repository(unitOfWork).Search(new TicketFilter(Keyword: "0999000003"), [9003], Now, new PageRequest(1));

        // Assert
        Assert.Equal(new[] { 9005, 9007 }, Ids(result));
    }

    [Theory]
    [InlineData(1, new[] { 9006, 9005, 9004 })]
    [InlineData(2, new[] { 9002, 9008, 9007 })]
    [InlineData(3, new[] { 9003, 9001 })]
    [InlineData(9, new int[0])]
    public void Search_Page_ReturnsItsRowsAndCountsEveryMatch(int number, int[] expected)
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        TicketSearchResult<TicketMatch> result =
            Repository(unitOfWork).Search(new TicketFilter(), [], Now, new PageRequest(number, size: 3));

        // Assert
        Assert.Equal(expected, Ids(result));
        Assert.Equal(8, result.Rows.TotalCount);
        Assert.Equal(3, result.OverdueCount);
    }

    [Theory]
    [InlineData("id", false, new[] { 9001, 9002, 9003, 9004, 9005, 9006, 9007, 9008 })]
    [InlineData("created", false, new[] { 9001, 9003, 9007, 9008, 9002, 9004, 9005, 9006 })]
    [InlineData("priority", true, new[] { 9007, 9008, 9001, 9005, 9003, 9002, 9006, 9004 })]
    [InlineData("state", false, new[] { 9004, 9005, 9008, 9001, 9007, 9002, 9003, 9006 })]
    [InlineData("due", false, new[] { 9001, 9003, 9007, 9002, 9004, 9005, 9006, 9008 })]
    [InlineData("Title; DROP TABLE tickets", false, new[] { 9006, 9005, 9004, 9002, 9008, 9007, 9003, 9001 })]
    public void Search_SortKey_OrdersByTheAllowedColumn(string key, bool descending, int[] expected)
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        TicketSearchResult<TicketMatch> result = Repository(unitOfWork)
            .Search(new TicketFilter(), [], Now, new PageRequest(1, sort: key, descending: descending));

        // Assert
        Assert.Equal(expected, Ids(result));
    }

    [Fact]
    public void Search_Rows_AreTheRightSubclassWithTheAgentName()
    {
        // Arrange
        using var database = NewDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<TicketMatch> rows = Repository(unitOfWork)
            .Search(new TicketFilter(), [], Now, new PageRequest(1, sort: "id")).Rows.Items;

        // Assert
        Assert.IsType<MaintenanceTicket>(rows[1].Ticket);
        Assert.Equal("Trần Văn Bình", rows[6].AgentName);
        Assert.Null(rows[3].AgentName);
    }

    [Fact]
    public void GetActiveByAgent_Agent_ReturnsUnfinishedTicketsEarliestDeadlineFirst()
    {
        // Arrange: besides 9008, give An the open complaint 9005, whose deadline is earlier.
        using var database = NewDatabase();
        CustomerCareTestRows.Run(database, "UPDATE tickets SET AssignedAgentId = 4 WHERE Id = 9005;");
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<SupportTicket> tickets = Repository(unitOfWork).GetActiveByAgent(4);

        // Assert
        Assert.Equal(new[] { 9005, 9008 }, tickets.Select(ticket => ticket.Id));
    }

    [Fact]
    public void GetForFollowUp_Now_ReturnsUnassignedLateAndResolvedTickets()
    {
        // Arrange: at 08/11 08:00. Add 9009, being handled by An and due the day before. Listed: resolved 9001 and
        // 9007, unassigned 9004 (late) and 9005 (not yet), late 9009. Left out: 9008 (assigned, not late), closed.
        using var database = NewDatabase();
        CustomerCareTestRows.Run(database, """
            INSERT INTO tickets (Id, Type, CustomerId, Title, Priority, State, AssignedAgentId, CreatedById, CreatedAt, DueAt)
            VALUES (9009, 'Complaint', 9001, 'Chờ xử lý', 'Medium', 'InProgress', 4, 1,
                    '2026-11-06 12:00:00', '2026-11-07 12:00:00');
            """);
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();

        // Act
        IReadOnlyList<SupportTicket> tickets = Repository(unitOfWork).GetForFollowUp(new DateTime(2026, 11, 8, 8, 0, 0));

        // Assert
        Assert.Equal(new[] { 9001, 9007, 9004, 9009, 9005 }, tickets.Select(ticket => ticket.Id));
    }

    private static TestDatabase NewDatabase()
    {
        var database = new TestDatabase();
        CustomerCareTestRows.RemoveCustomerCareSeed(database);
        CustomerCareTestRows.InsertCustomerStays(database);
        CustomerCareTestRows.InsertCustomerTickets(database);
        CustomerCareTestRows.Run(database, """
            INSERT INTO tickets (Id, Type, CustomerId, Title, Priority, State, AssignedAgentId, CreatedById, CreatedAt,
                                 DueAt, ResolvedAt, ResolutionNote)
            VALUES (9007, 'Complaint', 9003, 'Mất đồ', 'Urgent', 'Resolved', 5, 1,
                    '2026-11-03 09:00:00', '2026-11-03 15:00:00', '2026-11-03 18:00:00', 'Đã tìm thấy'),
                   (9008, 'ServiceRequest', 9001, 'Giảm 100% phí', 'High', 'InProgress', 4, 1,
                    '2026-11-04 09:00:00', '2026-11-09 09:00:00', NULL, NULL);
            """);
        return database;
    }

    private static TicketRepository Repository(UnitOfWork unitOfWork)
    {
        return CustomerCareTestRows.NewTicketRepository(unitOfWork);
    }

    private static IEnumerable<int> Ids(TicketSearchResult<TicketMatch> result)
    {
        return result.Rows.Items.Select(match => match.Ticket.Id);
    }
}
