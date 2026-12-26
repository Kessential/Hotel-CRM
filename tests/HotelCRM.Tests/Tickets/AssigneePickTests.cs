using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;

namespace HotelCRM.Tests.Tickets;

/// <summary>Q2, automatic assignment: the worked example of <c>04-quy-tac.md</c> (Engineering).</summary>
public class AssigneePickTests
{
    private static readonly Department Engineering = new(3, "ENG", "Kỹ thuật");

    [Fact]
    public void PickAssignee_Q2Example_PicksFewestTicketsThenSmallerId()
    {
        // Arrange: An (7) holds 2, Bình (8) 1, Cường (9) 1, Dũng (10) 5. Listed out of order on purpose.
        Agent[] agents = { Technician(10, "Dũng"), Technician(9, "Cường"), Technician(8, "Bình"), Technician(7, "An") };
        var counts = new Dictionary<int, int> { [7] = 2, [8] = 1, [9] = 1, [10] = 5 };

        // Act
        Agent chosen = Engineering.PickAssignee(agents, counts, TicketTestData.MaxActive);

        // Assert
        Assert.Equal(8, chosen.Id);
    }

    [Fact]
    public void PickAssignee_HolderHasFewestTickets_PicksAnotherAgent()
    {
        // Arrange: Bình (8) holds the ticket and has the fewest tickets (review of PR #51).
        Agent[] agents = { Technician(7, "An"), Technician(8, "Bình") };
        var counts = new Dictionary<int, int> { [7] = 2, [8] = 1 };

        // Act
        Agent chosen = Engineering.PickAssignee(agents, counts, TicketTestData.MaxActive, holderId: 8);

        // Assert
        Assert.Equal(7, chosen.Id);
    }

    [Fact]
    public void PickAssignee_OnlyTheHolderCanTake_ThrowsBusinessRule()
    {
        // Act: An (7) is full, Bình (8) already holds the ticket.
        var exception = Assert.Throws<BusinessRuleException>(() => Engineering.PickAssignee(
            new[] { Technician(7, "An"), Technician(8, "Bình") },
            new Dictionary<int, int> { [7] = 5, [8] = 1 }, TicketTestData.MaxActive, holderId: 8));

        // Assert
        Assert.Equal("Bộ phận Kỹ thuật không còn nhân viên nào khác nhận thêm được phiếu yêu cầu.", exception.Message);
    }

    [Fact]
    public void PickAssignee_EveryAgentFull_ThrowsBusinessRule()
    {
        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => Engineering.PickAssignee(
            new[] { Technician(10, "Dũng") }, new Dictionary<int, int> { [10] = 5 }, TicketTestData.MaxActive));

        // Assert
        Assert.Equal("Bộ phận Kỹ thuật không còn nhân viên nào nhận thêm được phiếu yêu cầu.", exception.Message);
    }

    [Fact]
    public void FindAssignee_Q2Example_ReturnsSameAgentAsPickAssignee()
    {
        // Arrange: the worked example above; "Tự động" on frm104 shows Bình (8) before the click.
        Agent[] agents = { Technician(10, "Dũng"), Technician(9, "Cường"), Technician(8, "Bình"), Technician(7, "An") };
        var counts = new Dictionary<int, int> { [7] = 2, [8] = 1, [9] = 1, [10] = 5 };

        // Act
        Agent? found = Engineering.FindAssignee(agents, counts, TicketTestData.MaxActive);

        // Assert
        Assert.Equal(8, found?.Id);
    }

    [Fact]
    public void FindAssignee_OnlyTheHolderCanTake_ReturnsNull()
    {
        // Act: An (7) is full, Bình (8) already holds the ticket; the preview says nobody instead of throwing.
        Agent? found = Engineering.FindAssignee(
            new[] { Technician(7, "An"), Technician(8, "Bình") },
            new Dictionary<int, int> { [7] = 5, [8] = 1 }, TicketTestData.MaxActive, holderId: 8);

        // Assert
        Assert.Null(found);
    }

    [Fact]
    public void FindAssignee_AgentWithoutCount_SkipsThatAgent()
    {
        // Arrange: Bình (8) joined the department after the loads were read, so the count is missing.
        Agent[] agents = { Technician(7, "An"), Technician(8, "Bình") };
        var counts = new Dictionary<int, int> { [7] = 2 };

        // Act
        Agent? found = Engineering.FindAssignee(agents, counts, TicketTestData.MaxActive);

        // Assert
        Assert.Equal(7, found?.Id);
    }

    [Fact]
    public void PickAssignee_NoAgentHasCount_ThrowsBusinessRule()
    {
        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => Engineering.PickAssignee(
            new[] { Technician(8, "Bình") }, new Dictionary<int, int>(), TicketTestData.MaxActive));

        // Assert
        Assert.Equal("Bộ phận Kỹ thuật không còn nhân viên nào nhận thêm được phiếu yêu cầu.", exception.Message);
    }

    private static Agent Technician(int id, string name)
    {
        return new Agent(id, name, "0901000000", "kt@hotel.example", $"kt{id}", "hash", "salt", Engineering);
    }
}
