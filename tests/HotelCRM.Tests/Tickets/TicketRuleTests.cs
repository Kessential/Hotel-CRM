using System.Globalization;
using HotelCRM.BLL.Factories;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;

namespace HotelCRM.Tests.Tickets;

/// <summary>Q2 (agent workload limit) and Q3 (priority boost, SLA deadline, overdue).</summary>
public class TicketRuleTests
{
    private const string BinhIsFull =
        "Nhân viên Trần Văn Bình đang giữ 5 phiếu yêu cầu chưa xong; mỗi nhân viên giữ tối đa 5 phiếu.";

    private static readonly DateTime _now = TicketTestData.Now;

    [Theory]
    [Trait("TC", "TC1-05")]
    [InlineData(4, true)]
    [InlineData(5, false)]
    public void CanTake_ActiveCountAroundMax_TrueOnlyBelowMax(int activeCount, bool expected)
    {
        // Arrange
        Agent binh = TicketTestData.Binh();

        // Act
        bool canTake = binh.CanTake(activeCount, TicketTestData.MaxActive);

        // Assert
        Assert.Equal(expected, canTake);
    }

    [Fact]
    [Trait("TC", "TC1-05")]
    public void AssignTo_AgentHolding4_AssignsTicket()
    {
        // Arrange
        SupportTicket ticket = TicketTestData.Ticket(new OpenState(), assignedAgentId: null);

        // Act
        ticket.AssignTo(TicketTestData.Binh(), activeCount: 4, TicketTestData.MaxActive);

        // Assert
        Assert.Equal(TicketTestData.BinhId, ticket.AssignedAgentId);
    }

    [Fact]
    [Trait("TC", "TC1-05")]
    public void AssignTo_AgentHolding5_ThrowsBusinessRuleAndStaysUnassigned()
    {
        // Arrange
        SupportTicket ticket = TicketTestData.Ticket(new OpenState(), assignedAgentId: null);

        // Act
        BusinessRuleException error = Assert.Throws<BusinessRuleException>(
            () => ticket.AssignTo(TicketTestData.Binh(), activeCount: 5, TicketTestData.MaxActive));

        // Assert
        Assert.Equal(BinhIsFull, error.Message);
        Assert.Null(ticket.AssignedAgentId);
    }

    [Fact]
    [Trait("TC", "TC1-05")]
    public void Reopen_ToAgentHolding4_MovesToInProgressAssignedToHim()
    {
        // Arrange: resolved by An at 08:00, reopened the same day to Bình.
        SupportTicket ticket = TicketTestData.ResolvedTicket(_now);

        // Act
        ticket.Reopen(_now.AddHours(1), TicketTestData.ReopenDays, TicketTestData.Binh(), activeCount: 4, TicketTestData.MaxActive);

        // Assert
        Assert.Equal(InProgressState.StateName, ticket.State.Name);
        Assert.Equal(TicketTestData.BinhId, ticket.AssignedAgentId);
    }

    [Fact]
    [Trait("TC", "TC1-05")]
    public void Reopen_ToAgentHolding5_ThrowsBusinessRuleAndStaysResolvedWithAn()
    {
        // Arrange
        SupportTicket ticket = TicketTestData.ResolvedTicket(_now);

        // Act
        BusinessRuleException error = Assert.Throws<BusinessRuleException>(() => ticket.Reopen(
            _now.AddHours(1), TicketTestData.ReopenDays, TicketTestData.Binh(), activeCount: 5, TicketTestData.MaxActive));

        // Assert
        Assert.Equal(BinhIsFull, error.Message);
        Assert.Equal(ResolvedState.StateName, ticket.State.Name);
        Assert.Equal(TicketTestData.AnId, ticket.AssignedAgentId);
    }

    /// <summary>The six tickets of the Q3 example (<c>04-quy-tac.md</c>), all filed 20/11/2026 08:00.</summary>
    [Theory]
    [Trait("TC", "TC1-06")]
    [InlineData("Complaint", "Gold", TicketPriority.Medium, TicketPriority.High, "2026-11-20 17:00")]
    [InlineData("Complaint", "Silver", TicketPriority.Medium, TicketPriority.Medium, "2026-11-21 05:36")]
    [InlineData("ServiceRequest", "Vip", TicketPriority.High, TicketPriority.Urgent, "2026-11-20 09:00")]
    [InlineData("Maintenance", "Standard", TicketPriority.Low, TicketPriority.Low, "2026-11-21 08:00")]
    [InlineData("Complaint", "Vip", TicketPriority.Low, TicketPriority.High, "2026-11-20 14:00")]
    [InlineData("Maintenance", "Gold", TicketPriority.Urgent, TicketPriority.Urgent, "2026-11-20 10:15")]
    public void Create_Q3Example_BoostsPriorityAndSetsDueAtFromHandTable(
        string typeKey, string tier, TicketPriority chosen, TicketPriority expectedPriority, string expectedDueAt)
    {
        // Arrange
        Dictionary<string, CustomerSlaProfile> tiers = new()
        {
            ["Standard"] = TicketTestData.Standard,
            ["Silver"] = TicketTestData.Silver,
            ["Gold"] = TicketTestData.Gold,
            ["Vip"] = TicketTestData.Vip,
        };
        TicketFactory factory = TicketTestData.Factories()[typeKey];

        // Act
        SupportTicket ticket = factory.Create(
            TicketTestData.CustomerId, "Phiếu ví dụ Q3", "Mô tả", chosen, tiers[tier],
            TicketTestData.ManagerId, _now, roomId: 305);

        // Assert
        Assert.Equal(expectedPriority, ticket.Priority);
        Assert.Equal(DateTime.ParseExact(expectedDueAt, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), ticket.DueAt);
    }

    [Theory]
    [Trait("TC", "TC1-06")]
    [InlineData(17, 0, false)]
    [InlineData(17, 1, true)]
    public void IsOverdue_ResolvedAroundDueAt_LateOnlyAfterDueAt(int hour, int minute, bool expected)
    {
        // Arrange: ticket 1 of Q3, due 20/11/2026 17:00.
        SupportTicket ticket = TicketTestData.ResolvedTicket(new DateTime(2026, 11, 20, hour, minute, 0));

        // Act
        bool overdue = ticket.IsOverdue(new DateTime(2026, 11, 25, 12, 0, 0));

        // Assert
        Assert.Equal(expected, overdue);
    }

    [Theory]
    [Trait("TC", "TC1-06")]
    [InlineData(17, 0, false)]
    [InlineData(17, 1, true)]
    public void IsOverdue_OpenTicketAroundDueAt_LateOnlyAfterDueAt(int hour, int minute, bool expected)
    {
        // Arrange
        SupportTicket ticket = TicketTestData.Ticket(new OpenState(), assignedAgentId: null);

        // Act
        bool overdue = ticket.IsOverdue(new DateTime(2026, 11, 20, hour, minute, 0));

        // Assert
        Assert.Equal(expected, overdue);
    }

    [Fact]
    [Trait("TC", "TC1-06")]
    public void IsOverdue_ReopenedTicketPastDueAt_IsLateDespiteEarlierResolution()
    {
        // Arrange: resolved 16:00 (on time), reopened 16:30, still being handled at 17:30.
        SupportTicket ticket = TicketTestData.ResolvedTicket(new DateTime(2026, 11, 20, 16, 0, 0));
        ticket.Reopen(new DateTime(2026, 11, 20, 16, 30, 0), TicketTestData.ReopenDays, TicketTestData.An(), 0, TicketTestData.MaxActive);

        // Act
        bool overdue = ticket.IsOverdue(new DateTime(2026, 11, 20, 17, 30, 0));

        // Assert
        Assert.True(overdue);
    }

    // Q3, first half: the tier boost raises the priority by that many levels and stops at Urgent.
    [Theory]
    [Trait("TC", "TC1-08")]
    [InlineData(TicketPriority.Low, 0, TicketPriority.Low)]
    [InlineData(TicketPriority.Low, 1, TicketPriority.Medium)]
    [InlineData(TicketPriority.Medium, 2, TicketPriority.Urgent)]
    [InlineData(TicketPriority.High, 2, TicketPriority.Urgent)]
    [InlineData(TicketPriority.Urgent, 1, TicketPriority.Urgent)]
    [InlineData(TicketPriority.Medium, -1, TicketPriority.Medium)]
    public void RaisePriority_BoostAroundUrgent_RaisesButNeverPastUrgent(
        TicketPriority requested, int boost, TicketPriority expected)
    {
        // Act
        TicketPriority raised = SupportTicket.RaisePriority(requested, boost);

        // Assert
        Assert.Equal(expected, raised);
    }
}
