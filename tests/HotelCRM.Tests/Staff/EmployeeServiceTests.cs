using HotelCRM.BLL.Security;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.Tests.Fakes;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Staff;

/// <summary>
/// F1.2 (frm101): what <see cref="EmployeeService"/> checks, looks up, lets the Domain decide and saves (P3-M8).
/// Not one of the TC1 cases of <c>10-kiem-thu.md</c>, so no TC trait.
/// </summary>
public class EmployeeServiceTests
{
    private const int AdminId = 1;
    private const int ManagerId = 2;
    private const int AnId = 4;
    private const int BinhId = 5;

    // 20/11/2026 18:00: one hour after ticket 12 of TicketTestData was due (17:00).
    private static readonly DateTime _now = new(2026, 11, 20, 18, 0, 0);

    private static readonly Department _guest = new(1, "GUEST", "Quan hệ khách hàng");
    private static readonly Department _house = new(2, "HOUSE", "Buồng phòng");
    private static readonly Department _eng = new(3, "ENG", "Kỹ thuật");
    private static readonly Department _front = new(4, "FRONT", "Tiền sảnh");

    private readonly FakeEmployeeRepository _employees = new();
    private readonly FakeDepartmentRepository _departments = new();
    private readonly FakeTicketRepository _tickets = new();

    public EmployeeServiceTests()
    {
        foreach (Department department in new[] { _guest, _house, _eng, _front })
        {
            _departments.Put(department);
        }
    }

    [Fact]
    public void GetDepartments_ByAgent_ThrowsAuthorizationBeforeAnyLookup()
    {
        // Arrange
        Employee agent = An();

        // Act
        var exception = Assert.Throws<AuthorizationException>(() => Service().GetDepartments(agent));

        // Assert
        Assert.Equal("Bạn không có quyền xem danh sách nhân viên.", exception.Message);
        Assert.Equal(0, _employees.Lookups);
    }

    [Fact]
    public void SaveEmployee_ByManager_ThrowsAuthorizationAndSavesNothing()
    {
        // Act
        var exception = Assert.Throws<AuthorizationException>(() => Service().SaveEmployee(Manager(), NewAgentDraft("Matkhau@1")));

        // Assert
        Assert.Equal("Bạn không có quyền thêm, sửa tài khoản, phòng ban, nhân viên.", exception.Message);
        Assert.Equal(0, _employees.Lookups);
        Assert.Empty(_employees.Saved);
    }

    [Fact]
    public void GetDepartments_StaffAndTickets_AddsUpPerDepartment()
    {
        // Arrange: GUEST has the admin (0 tickets), the manager (0) and An (3); HOUSE has Bình, locked, still
        // holding 2; ENG and FRONT have nobody.
        _employees.Put(Admin());
        _employees.Put(Manager());
        _employees.Put(An(), activeTickets: 3);
        _employees.Put(Binh(isActive: false), activeTickets: 2);

        // Act
        IReadOnlyList<DepartmentSummary> rows = Service().GetDepartments(Manager());

        // Assert: hand count per row (staff, active staff, tickets) and the kinds routed to each code (Q2).
        Assert.Equal(new[] { "GUEST", "HOUSE", "ENG", "FRONT" }, rows.Select(r => r.Department.Code));
        Assert.Equal(new[] { 3, 1, 0, 0 }, rows.Select(r => r.EmployeeCount));
        Assert.Equal(new[] { 3, 0, 0, 0 }, rows.Select(r => r.ActiveEmployeeCount));
        Assert.Equal(new[] { 3, 2, 0, 0 }, rows.Select(r => r.ActiveTicketCount));
        Assert.Equal(new[] { "Khiếu nại" }, rows[0].HandledTicketTypes);
        Assert.Equal(new[] { "Yêu cầu dịch vụ" }, rows[1].HandledTicketTypes);
        Assert.Equal(new[] { "Sửa chữa" }, rows[2].HandledTicketTypes);
        Assert.Empty(rows[3].HandledTicketTypes);
    }

    [Fact]
    public void GetEmployees_Guest_GivesHeldCountToAgentsOnlyAndMarksLateTicket()
    {
        // Arrange: ticket 12 (due 17:00) is in progress with An; the clock says 18:00.
        _employees.Put(Manager());
        _employees.Put(An(), activeTickets: 1);
        _tickets.PutActive(_guest.Id, TicketTestData.Ticket(new InProgressState(), AnId));

        // Act
        DepartmentStaff detail = Service().GetEmployees(Manager(), _guest.Id);

        // Assert
        Assert.Equal(5, detail.MaxActiveTickets);
        Assert.Equal(new[] { ManagerId, AnId }, detail.Employees.Select(r => r.Employee.Id));
        Assert.Equal(new[] { false, true }, detail.Employees.Select(r => r.HoldsTickets));
        Assert.Equal(1, detail.Employees[1].ActiveTicketCount);
        HeldTicketRow ticket = Assert.Single(detail.Tickets);
        Assert.Equal(TicketTestData.TicketId, ticket.Id);
        Assert.Equal("Nguyễn Văn An", ticket.AgentName);
        Assert.Equal("Đang xử lý", ticket.StateDisplayName);
        Assert.True(ticket.IsOverdue);
    }

    [Fact]
    public void GetEmployees_UnknownDepartment_ThrowsBusinessRule()
    {
        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => Service().GetEmployees(Admin(), 99));

        // Assert
        Assert.Equal("Không tìm thấy phòng ban 99.", exception.Message);
    }

    [Fact]
    public void SaveEmployee_UsernameTakenIgnoringCase_ThrowsBusinessRuleAndSavesNothing()
    {
        // Arrange: "an" exists; the new employee types "AN".
        _employees.Put(An());
        EmployeeDraft draft = NewAgentDraft("Matkhau@1") with { Username = "AN" };

        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => Service().SaveEmployee(Admin(), draft));

        // Assert
        Assert.Equal("Tên đăng nhập AN đã được dùng.", exception.Message);
        Assert.Empty(_employees.Saved);
    }

    [Theory]
    [InlineData("", "Cần nhập mật khẩu.")]
    [InlineData("1234567", "Mật khẩu mới phải có ít nhất 8 ký tự.")]
    public void SaveEmployee_NewWithMissingOrShortPassword_ThrowsValidation(string password, string message)
    {
        // Act
        var exception = Assert.Throws<ValidationException>(() => Service().SaveEmployee(Admin(), NewAgentDraft(password)));

        // Assert
        Assert.Equal(message, exception.Message);
        Assert.Empty(_employees.Saved);
    }

    [Fact]
    public void SaveEmployee_NewWithEightCharPassword_SavesActiveAgentWithThatPassword()
    {
        // Act: 8 characters, the shortest accepted.
        int id = Service().SaveEmployee(Admin(), NewAgentDraft("12345678"));

        // Assert
        Employee saved = Assert.Single(_employees.Saved);
        Assert.Equal(1, id);
        Assert.Equal(EmployeeRole.Agent, saved.Role);
        Assert.True(saved.IsActive);
        Assert.Equal(_house.Id, saved.Department.Id);
        Assert.True(PasswordHasher.Verify("12345678", saved.PasswordHash, saved.Salt));
    }

    [Fact]
    public void SaveEmployee_EditOwnUsernameWithoutPassword_KeepsHashLockAndBecomesManager()
    {
        // Arrange: Bình is locked, holds no ticket, and keeps his own username.
        Employee binh = Binh(isActive: false);
        _employees.Put(binh);
        var draft = new EmployeeDraft(BinhId, "Trần Văn Bình", "BINH", "0901000005", "binh@hotel.example",
            EmployeeRole.Manager, _guest.Id, Password: "");

        // Act
        Service().SaveEmployee(Admin(), draft);

        // Assert: a Manager object with the same Id now, same hash and salt, still locked.
        Employee saved = Assert.Single(_employees.Saved);
        Assert.IsType<Manager>(saved);
        Assert.Equal(BinhId, saved.Id);
        Assert.Equal(binh.PasswordHash, saved.PasswordHash);
        Assert.Equal(binh.Salt, saved.Salt);
        Assert.False(saved.IsActive);
        Assert.Equal(_guest.Id, saved.Department.Id);
    }

    [Fact]
    public void SaveEmployee_AgentHoldingTicketsChangesRole_ThrowsBusinessRule()
    {
        // Arrange: An holds 2 active tickets.
        _employees.Put(An(), activeTickets: 2);
        var draft = new EmployeeDraft(AnId, "Nguyễn Văn An", "an", "0901000004", "an@hotel.example",
            EmployeeRole.Manager, _guest.Id, Password: null);

        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => Service().SaveEmployee(Admin(), draft));

        // Assert
        Assert.Equal(
            "Nhân viên Nguyễn Văn An đang giữ 2 phiếu yêu cầu chưa xong; phân công lại trước khi đổi vai trò.",
            exception.Message);
        Assert.Empty(_employees.Saved);
    }

    [Fact]
    public void SaveEmployee_AdministratorChangesOwnRole_ThrowsBusinessRule()
    {
        // Arrange: the only administrator of the seed demoting themselves would leave nobody to undo it.
        _employees.Put(Admin());
        var draft = new EmployeeDraft(AdminId, "Quản Trị", "admin", "0901000001", "admin@hotel.example",
            EmployeeRole.Manager, _guest.Id, Password: null);

        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => Service().SaveEmployee(Admin(), draft));

        // Assert
        Assert.Equal("Không thể đổi vai trò của tài khoản đang đăng nhập.", exception.Message);
        Assert.Empty(_employees.Saved);
    }

    [Fact]
    public void SetActive_OwnAccount_ThrowsBusinessRule()
    {
        // Arrange
        _employees.Put(Admin());

        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => Service().SetActive(Admin(), AdminId, false));

        // Assert
        Assert.Equal("Không thể khóa tài khoản đang đăng nhập.", exception.Message);
        Assert.Empty(_employees.Saved);
    }

    [Fact]
    public void SetActive_LockAgentHoldingTickets_SavesLockedAgent()
    {
        // Arrange: tickets stay assigned, so holding some does not stop the lock.
        _employees.Put(An(), activeTickets: 3);

        // Act
        Service().SetActive(Admin(), AnId, false);

        // Assert
        Employee saved = Assert.Single(_employees.Saved);
        Assert.Equal(AnId, saved.Id);
        Assert.False(saved.IsActive);
    }

    [Fact]
    public void SaveDepartment_NewWithExistingCodeInLowerCase_ThrowsBusinessRule()
    {
        // Act: "guest" becomes GUEST, which exists.
        var exception = Assert.Throws<BusinessRuleException>(() => Service().SaveDepartment(Admin(), null, " guest ", "Khách VIP"));

        // Assert
        Assert.Equal("Mã phòng ban GUEST đã được dùng.", exception.Message);
        Assert.Empty(_departments.Saved);
    }

    [Fact]
    public void SaveDepartment_EditWithOtherCode_RenamesAndKeepsCode()
    {
        // Act: the code sent is ignored when editing; only the name changes.
        Department returned = Service().SaveDepartment(Admin(), _front.Id, "LOBBY", "Sảnh đón");

        // Assert
        Department saved = Assert.Single(_departments.Saved);
        Assert.Equal(_front.Id, returned.Id);
        Assert.Equal("FRONT", saved.Code);
        Assert.Equal("Sảnh đón", saved.Name);
    }

    private EmployeeService Service()
    {
        return new EmployeeService(
            _employees,
            _departments,
            _tickets,
            new FakeUnitOfWork(),
            new FixedClock(_now),
            new BusinessSettings(TicketTestData.MaxActive, TicketTestData.ReopenDays),
            TicketTestData.Factories().Values.ToList());
    }

    private static EmployeeDraft NewAgentDraft(string password)
    {
        return new EmployeeDraft(null, "Lê Thị Mai", "mai.lt", "0901000099", "mai.lt@hotel.example",
            EmployeeRole.Agent, _house.Id, password);
    }

    private static Employee Admin()
    {
        return new Administrator(AdminId, "Phạm Quốc Huy", "0901000001", "admin@hotel.example", "admin", "hash", "salt", _guest);
    }

    private static Employee Manager()
    {
        return new Manager(ManagerId, "Trần Thị Mai", "0901000002", "quanly@hotel.example", "quanly", "hash", "salt", _guest);
    }

    private static Employee An()
    {
        return new Agent(AnId, "Nguyễn Văn An", "0901000004", "an@hotel.example", "an", "hash", "salt", _guest);
    }

    private static Employee Binh(bool isActive)
    {
        return new Agent(BinhId, "Trần Văn Bình", "0901000005", "binh@hotel.example", "binh", "hash-binh", "salt-binh",
            _house, isActive);
    }
}
