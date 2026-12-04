using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Tickets;

/// <summary>Q1: the state transitions of a ticket (State pattern), <c>08-hanh-vi.md</c> table 2.1.</summary>
public class TicketStateTests
{
    private static readonly DateTime _now = TicketTestData.Now;

    [Fact]
    [Trait("TC", "TC1-01")]
    public void Lifecycle_OpenAssignedTicket_GoesThroughInProgressResolvedClosed()
    {
        // Arrange
        SupportTicket ticket = TicketTestData.Ticket(new OpenState(), TicketTestData.AnId);
        DateTime resolvedAt = new(2026, 11, 20, 10, 0, 0);
        DateTime closedAt = new(2026, 11, 20, 11, 0, 0);

        // Act
        ticket.Start(_now);
        string afterStart = ticket.State.Name;
        ticket.Resolve("Đã đổi phòng cho khách", resolvedAt);
        string afterResolve = ticket.State.Name;
        ticket.Close(closedAt);

        // Assert
        Assert.Equal(InProgressState.StateName, afterStart);
        Assert.Equal(ResolvedState.StateName, afterResolve);
        Assert.Equal(ClosedState.StateName, ticket.State.Name);
        Assert.Equal(resolvedAt, ticket.ResolvedAt);
        Assert.Equal("Đã đổi phòng cho khách", ticket.ResolutionNote);
        Assert.Equal(closedAt, ticket.ClosedAt);
    }

    [Fact]
    [Trait("TC", "TC1-01")]
    public void Start_UnassignedTicket_ThrowsBusinessRuleAndStaysOpen()
    {
        // Arrange
        SupportTicket ticket = TicketTestData.Ticket(new OpenState(), assignedAgentId: null);

        // Act
        BusinessRuleException error = Assert.Throws<BusinessRuleException>(() => ticket.Start(_now));

        // Assert
        Assert.Equal("Phiếu yêu cầu 12 chưa được phân công, không thể bắt đầu xử lý.", error.Message);
        Assert.Equal(OpenState.StateName, ticket.State.Name);
    }

    [Fact]
    [Trait("TC", "TC1-01")]
    public void Resolve_OpenTicket_ThrowsBusinessRuleAndStaysOpen()
    {
        // Arrange: skipping Start.
        SupportTicket ticket = TicketTestData.Ticket(new OpenState(), TicketTestData.AnId);

        // Act
        BusinessRuleException error = Assert.Throws<BusinessRuleException>(
            () => ticket.Resolve("Đã đổi phòng cho khách", _now));

        // Assert
        Assert.Equal("Phiếu yêu cầu 12 đang ở trạng thái Mới, không thể giải quyết.", error.Message);
        Assert.Equal(OpenState.StateName, ticket.State.Name);
    }

    [Theory]
    [Trait("TC", "TC1-02")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_EmptyNote_ThrowsValidationAndStaysInProgress(string? note)
    {
        // Arrange
        SupportTicket ticket = TicketTestData.Ticket(new InProgressState(), TicketTestData.AnId);

        // Act
        ValidationException error = Assert.Throws<ValidationException>(() => ticket.Resolve(note!, _now));

        // Assert
        Assert.Equal("Cần nhập ghi chú cách giải quyết.", error.Message);
        Assert.Equal(InProgressState.StateName, ticket.State.Name);
        Assert.Null(ticket.ResolvedAt);
        Assert.Null(ticket.ResolutionNote);
    }

    [Fact]
    [Trait("TC", "TC1-02")]
    public void Resolve_OneCharacterNote_MovesToResolved()
    {
        // Arrange
        SupportTicket ticket = TicketTestData.Ticket(new InProgressState(), TicketTestData.AnId);

        // Act
        ticket.Resolve("x", _now);

        // Assert
        Assert.Equal(ResolvedState.StateName, ticket.State.Name);
        Assert.Equal("x", ticket.ResolutionNote);
    }

    [Theory]
    [Trait("TC", "TC1-03")]
    [InlineData("bắt đầu xử lý")]
    [InlineData("giải quyết")]
    [InlineData("đóng")]
    [InlineData("mở lại")]
    [InlineData("phân công")]
    public void AnyAction_ClosedTicket_ThrowsBusinessRuleAndChangesNothing(string action)
    {
        // Arrange: closed ticket 12, held by An.
        DateTime resolvedAt = new(2026, 11, 20, 10, 0, 0);
        DateTime closedAt = new(2026, 11, 20, 11, 0, 0);
        SupportTicket ticket = TicketTestData.Ticket(
            new ClosedState(), TicketTestData.AnId, resolvedAt, "Đã đổi phòng cho khách", closedAt);
        DateTime later = closedAt.AddHours(1);
        Dictionary<string, Action> actions = new()
        {
            ["bắt đầu xử lý"] = () => ticket.Start(later),
            ["giải quyết"] = () => ticket.Resolve("Làm lại", later),
            ["đóng"] = () => ticket.Close(later),
            ["mở lại"] = () => ticket.Reopen(later, TicketTestData.ReopenDays, TicketTestData.An(), 0, TicketTestData.MaxActive),
            ["phân công"] = () => ticket.AssignTo(TicketTestData.Binh(), 0, TicketTestData.MaxActive),
        };

        // Act
        BusinessRuleException error = Assert.Throws<BusinessRuleException>(actions[action]);

        // Assert
        Assert.Equal($"Phiếu yêu cầu 12 đang ở trạng thái Đã đóng, không thể {action}.", error.Message);
        Assert.Equal(ClosedState.StateName, ticket.State.Name);
        Assert.Equal(closedAt, ticket.ClosedAt);
        Assert.Equal(TicketTestData.AnId, ticket.AssignedAgentId);
    }

    [Theory]
    [Trait("TC", "TC1-04")]
    [InlineData(9, 59)]
    [InlineData(10, 0)]
    public void Reopen_WithinReopenDays_MovesToInProgressAndKeepsResolution(int hour, int minute)
    {
        // Arrange: resolved 10/11/2026 10:00, so the last moment to reopen is 17/11/2026 10:00.
        DateTime resolvedAt = new(2026, 11, 10, 10, 0, 0);
        SupportTicket ticket = TicketTestData.ResolvedTicket(resolvedAt);
        DateTime reopenAt = new(2026, 11, 17, hour, minute, 0);

        // Act
        ticket.Reopen(reopenAt, TicketTestData.ReopenDays, TicketTestData.An(), activeCount: 0, TicketTestData.MaxActive);

        // Assert
        Assert.Equal(InProgressState.StateName, ticket.State.Name);
        Assert.Equal(resolvedAt, ticket.ResolvedAt);
        Assert.Equal("Đã đổi phòng cho khách", ticket.ResolutionNote);
    }

    [Fact]
    [Trait("TC", "TC1-04")]
    public void Reopen_OneMinuteAfterReopenDays_ThrowsBusinessRuleAndStaysResolved()
    {
        // Arrange
        SupportTicket ticket = TicketTestData.ResolvedTicket(new DateTime(2026, 11, 10, 10, 0, 0));
        DateTime tooLate = new(2026, 11, 17, 10, 1, 0);

        // Act
        BusinessRuleException error = Assert.Throws<BusinessRuleException>(() => ticket.Reopen(
            tooLate, TicketTestData.ReopenDays, TicketTestData.An(), activeCount: 0, TicketTestData.MaxActive));

        // Assert
        Assert.Equal(
            "Phiếu yêu cầu 12 chỉ mở lại được trong 7 ngày sau khi giải quyết (đến 17/11/2026 10:00).",
            error.Message);
        Assert.Equal(ResolvedState.StateName, ticket.State.Name);
    }

    [Fact]
    public void Close_ResolvedComplaint_NotifiesObserverWithOneClosingChange()
    {
        // Arrange
        SupportTicket ticket = TicketTestData.ResolvedTicket(new DateTime(2026, 11, 20, 10, 0, 0));
        var observer = new RecordingTicketObserver();
        ticket.Attach(observer);
        DateTime closedAt = new(2026, 11, 20, 11, 0, 0);

        // Act
        ticket.Close(closedAt);

        // Assert: complaint 12 of customer 5, 50 goodwill points (Q12)
        TicketStateChange change = Assert.Single(observer.Received);
        Assert.Equal(new TicketStateChange(12, 5, "Phòng ồn", "Resolved", "Closed", closedAt, 50), change);
        Assert.True(change.IsClosing);
    }
}
