using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Tickets;

/// <summary>
/// Unit tests of <see cref="TicketService"/> with fakes for the repositories and for the TV2 subsystem
/// (TC1-07, TC1-08, and the events and log lines of UC04).
/// </summary>
public class TicketServiceTests
{
    private const int StandardId = 1;
    private const int SilverId = 2;
    private const int GoldId = 3;
    private const int VipId = 4;
    private const int ActiveRoomId = 305;

    private readonly FakeTicketRepository _tickets = new();
    private readonly FakeEmployeeRepository _employees = new();
    private readonly FakeCustomerDirectory _customers = new();
    private readonly FakeStayLookup _stays = new();
    private readonly RecordingTicketObserver _observer = new();

    public TicketServiceTests()
    {
        // TC1-07: customer 5 is staying in room 305.
        _customers.Add(TicketTestData.CustomerId, TicketTestData.Standard);
        _stays.AddActiveStay(TicketTestData.CustomerId, ActiveRoomId);
        // TC1-08: one customer per tier.
        _customers.Add(StandardId, TicketTestData.Standard);
        _customers.Add(SilverId, TicketTestData.Silver);
        _customers.Add(GoldId, TicketTestData.Gold);
        _customers.Add(VipId, TicketTestData.Vip);
    }

    [Fact]
    [Trait("TC", "TC1-07")]
    public void CreateTicket_MaintenanceRoomOfActiveStay_SavesTicketWithRoom()
    {
        // Act
        int id = Service().CreateTicket(Manager(), Maintenance(ActiveRoomId));

        // Assert
        SupportTicket saved = Assert.Single(_tickets.Added);
        Assert.Equal(1, id);
        Assert.IsType<MaintenanceTicket>(saved);
        Assert.Equal(ActiveRoomId, saved.RoomId);
        Assert.Equal(TicketTestData.ManagerId, saved.CreatedById);
    }

    [Fact]
    [Trait("TC", "TC1-07")]
    public void CreateTicket_MaintenanceRoomNotInActiveStay_ThrowsAndSavesNothing()
    {
        // Act
        var exception = Assert.Throws<BusinessRuleException>(
            () => Service().CreateTicket(Manager(), Maintenance(roomId: 306)));

        // Assert
        Assert.Equal("Phòng đã chọn không thuộc lượt lưu trú đang ở của khách này.", exception.Message);
        Assert.Empty(_tickets.Added);
    }

    [Fact]
    [Trait("TC", "TC1-07")]
    public void CreateTicket_MaintenanceWithoutRoom_ThrowsValidationAndSavesNothing()
    {
        // Act
        var exception = Assert.Throws<ValidationException>(
            () => Service().CreateTicket(Manager(), Maintenance(roomId: null)));

        // Assert
        Assert.Equal("Phiếu sửa chữa phải chọn phòng cần sửa.", exception.Message);
        Assert.Empty(_tickets.Added);
    }

    [Fact]
    [Trait("TC", "TC1-07")]
    public void CreateTicket_ComplaintWithoutRoom_SavesTicket()
    {
        // Act
        Service().CreateTicket(Manager(), Complaint(TicketTestData.CustomerId, TicketPriority.Medium));

        // Assert
        Assert.Null(Assert.Single(_tickets.Added).RoomId);
    }

    // Complaint filed 20/11/2026 08:00. Hand table (10-kiem-thu.md TC1-08): hours = 24 × multiplier of the
    // stored priority × tier factor, written here as the resulting day and time.
    [Theory]
    [Trait("TC", "TC1-08")]
    [InlineData(StandardId, TicketPriority.Medium, TicketPriority.Medium, 21, 8, 0)]
    [InlineData(SilverId, TicketPriority.Medium, TicketPriority.Medium, 21, 5, 36)]
    [InlineData(GoldId, TicketPriority.Medium, TicketPriority.High, 20, 17, 0)]
    [InlineData(VipId, TicketPriority.Medium, TicketPriority.Urgent, 20, 11, 0)]
    [InlineData(VipId, TicketPriority.High, TicketPriority.Urgent, 20, 11, 0)]
    [InlineData(GoldId, TicketPriority.Urgent, TicketPriority.Urgent, 20, 12, 30)]
    public void CreateTicket_CustomerTier_BoostsPriorityAndSetsDueTime(
        int customerId, TicketPriority chosen, TicketPriority stored, int day, int hour, int minute)
    {
        // Act
        Service().CreateTicket(Manager(), Complaint(customerId, chosen));

        // Assert
        SupportTicket saved = Assert.Single(_tickets.Added);
        Assert.Equal(stored, saved.Priority);
        Assert.Equal(new DateTime(2026, 11, day, hour, minute, 0), saved.DueAt);
    }

    [Fact]
    [Trait("TC", "TC1-08")]
    public void CreateTicket_UnknownCustomer_ThrowsAndSavesNothing()
    {
        // Act
        var exception = Assert.Throws<BusinessRuleException>(
            () => Service().CreateTicket(Manager(), Complaint(customerId: 31, TicketPriority.Medium)));

        // Assert
        Assert.Equal("Không tìm thấy khách hàng 31.", exception.Message);
        Assert.Empty(_tickets.Added);
    }

    [Fact]
    public void Close_ResolvedTicket_NotifiesObserverAndWritesOneCloseLine()
    {
        // Arrange
        _tickets.Put(TicketTestData.ResolvedTicket(new DateTime(2026, 11, 20, 10, 0, 0)));

        // Act
        Service().Close(Manager(), TicketTestData.TicketId);

        // Assert
        Assert.Equal(new[] { "Resolved>Closed" }, _observer.Changes);
        Assert.Single(_tickets.Updated);
        TicketLog line = Assert.Single(_tickets.Logs);
        Assert.Equal(TicketAction.Close, line.Action);
        Assert.Equal(ResolvedState.StateName, line.FromState!.Name);
        Assert.Equal(ClosedState.StateName, line.ToState.Name);
        Assert.Equal(TicketTestData.ManagerId, line.EmployeeId);
        Assert.Equal(TicketTestData.Now, line.At);
    }

    [Fact]
    public void Reopen_ForAnotherAgent_LogsTheNewAgentAndTheReason()
    {
        // Arrange: resolved by An an hour before "now"; Bình holds no ticket.
        _tickets.Put(TicketTestData.ResolvedTicket(new DateTime(2026, 11, 20, 7, 0, 0)));
        _employees.Put(TicketTestData.Binh());
        _tickets.ActiveCounts[TicketTestData.BinhId] = 0;

        // Act
        Service().Reopen(Manager(), TicketTestData.TicketId, TicketTestData.BinhId, "Khách báo vẫn còn ồn");

        // Assert
        Assert.Equal(TicketTestData.BinhId, Assert.Single(_tickets.Updated).AssignedAgentId);
        TicketLog line = Assert.Single(_tickets.Logs);
        Assert.Equal(TicketAction.Reopen, line.Action);
        Assert.Equal("Giao cho Trần Văn Bình. Khách báo vẫn còn ồn", line.Note);
    }

    [Fact]
    public void AssignManually_ToAgentAlreadyHoldingIt_ThrowsAndWritesNothing()
    {
        // Arrange: Bình holds 5 tickets, ticket 12 among them (review of PR #48): without the early check
        // Bình would be refused for holding the maximum, although the reassignment changes nothing.
        _tickets.Put(TicketTestData.Ticket(new InProgressState(), TicketTestData.BinhId));
        _employees.Put(TicketTestData.Binh());
        _tickets.ActiveCounts[TicketTestData.BinhId] = 5;

        // Act
        var exception = Assert.Throws<BusinessRuleException>(
            () => Service().AssignManually(Manager(), TicketTestData.TicketId, TicketTestData.BinhId));

        // Assert
        Assert.Equal("Phiếu yêu cầu 12 đã giao cho nhân viên này.", exception.Message);
        Assert.Empty(_tickets.Updated);
        Assert.Empty(_tickets.Logs);
    }

    [Fact]
    public void Close_UnknownTicket_ThrowsNotFound()
    {
        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => Service().Close(Manager(), 99));

        // Assert
        Assert.Equal("Không tìm thấy phiếu yêu cầu 99.", exception.Message);
    }

    private TicketService Service()
    {
        return new TicketService(
            _tickets,
            _employees,
            new FakeDepartmentRepository(),
            TicketTestData.Factories(),
            new ITicketObserver[] { _observer },
            _customers,
            _stays,
            new FakeUnitOfWork(),
            new FixedClock(TicketTestData.Now),
            new BusinessSettings(TicketTestData.MaxActive, TicketTestData.ReopenDays));
    }

    private static NewTicketRequest Maintenance(int? roomId)
    {
        return new NewTicketRequest(
            MaintenanceTicket.TypeKey, TicketTestData.CustomerId, roomId,
            "Điều hòa không lạnh", "Phòng nóng từ tối qua.", TicketPriority.Medium);
    }

    private static NewTicketRequest Complaint(int customerId, TicketPriority priority)
    {
        return new NewTicketRequest(
            ComplaintTicket.TypeKey, customerId, null, "Phòng ồn", "Phòng bên cạnh mở nhạc to cả đêm.", priority);
    }

    private static Manager Manager()
    {
        return new Manager(
            TicketTestData.ManagerId, "Trần Thị Mai", "0901000002", "quanly@hotel.example", "quanly", "hash", "salt",
            new Department(1, "GUEST", "Quan hệ khách hàng"));
    }
}
