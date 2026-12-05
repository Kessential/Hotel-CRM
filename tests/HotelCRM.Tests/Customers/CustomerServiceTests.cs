using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Customers;

/// <summary>TC2-10 (service part) and short checks of <see cref="CustomerService"/>, on fakes only.</summary>
public class CustomerServiceTests
{
    private const int CustomerId = 1;
    private const int ReceptionistId = 3;

    private readonly FakeCustomerRepository _customers = new();
    private readonly FakeBookingRepository _bookings = new();
    private readonly FakeCampaignRepository _campaigns = new();
    private readonly FakeInteractionRepository _interactions = new();
    private readonly FakePointTransactionRepository _points = new();
    private readonly FakeTicketQuery _tickets = new();
    private readonly FakeEmployeeDirectory _employees = new();

    public CustomerServiceTests()
    {
        _customers.Put(CustomerTestData.NewCustomer(CustomerId));
    }

    // ---- TC2-10: Q13 through the service ----

    [Fact]
    [Trait("TC", "TC2-10")]
    public void Delete_CustomerWithClosedTicket_ThrowsBusinessRuleAndKeepsCustomer()
    {
        _tickets.AddTicket(CustomerId, new CustomerTicket(7, "Khiếu nại", "Phòng ồn", "Đã đóng", CustomerTestData.Now));

        Assert.Throws<BusinessRuleException>(() => NewService().Delete(Manager(), CustomerId));

        Assert.Empty(_customers.Deleted);
    }

    [Fact]
    [Trait("TC", "TC2-10")]
    public void Delete_CustomerWithCancelledBooking_ThrowsBusinessRuleAndKeepsCustomer()
    {
        _bookings.Rows.Add(Booking(1, BookingStatus.Cancelled, 2_500_000m));

        Assert.Throws<BusinessRuleException>(() => NewService().Delete(Manager(), CustomerId));

        Assert.Empty(_customers.Deleted);
    }

    [Fact]
    [Trait("TC", "TC2-10")]
    public void Delete_CustomerOnlyInACampaign_ThrowsBusinessRuleAndKeepsCustomer()
    {
        _campaigns.Targets.Add(CustomerId);

        Assert.Throws<BusinessRuleException>(() => NewService().Delete(Manager(), CustomerId));

        Assert.Empty(_customers.Deleted);
    }

    [Fact]
    [Trait("TC", "TC2-10")]
    public void Delete_CustomerWithOnlyAnInteraction_ThrowsBusinessRuleNamingIt()
    {
        _interactions.Items.Add(NewInteraction(ContactChannel.Phone, ReceptionistId, ticketId: null));

        var error = Assert.Throws<BusinessRuleException>(() => NewService().Delete(Manager(), CustomerId));

        Assert.Equal("Không xóa được khách Nguyễn Văn An vì đã có tương tác.", error.Message);
        Assert.Empty(_customers.Deleted);
    }

    [Fact]
    [Trait("TC", "TC2-10")]
    public void Delete_CustomerWithoutHistory_DeletesCustomer()
    {
        NewService().Delete(Manager(), CustomerId);

        Assert.Equal([CustomerId], _customers.Deleted);
    }

    // ---- permissions (Q6) ----

    [Fact]
    public void Delete_ByReceptionist_ThrowsAuthorizationAndKeepsCustomer()
    {
        Assert.Throws<AuthorizationException>(() => NewService().Delete(Receptionist(), CustomerId));

        Assert.Empty(_customers.Deleted);
    }

    [Fact]
    public void Create_ByAgent_ThrowsAuthorizationAndAddsNothing()
    {
        Assert.Throws<AuthorizationException>(() => NewService().Create(Agent(), Draft()));

        Assert.Empty(_customers.Added);
    }

    [Fact]
    public void Update_ByAgent_ThrowsAuthorizationAndWritesNothing()
    {
        Assert.Throws<AuthorizationException>(() => NewService().Update(Agent(), CustomerId, Draft()));

        Assert.Empty(_customers.Updated);
    }

    [Fact]
    public void AddInteraction_ByAgent_ThrowsAuthorizationAndAddsNothing()
    {
        Assert.Throws<AuthorizationException>(
            () => NewService().AddInteraction(Agent(), CustomerId, ContactChannel.Phone, "Gọi lại khách."));

        Assert.Empty(_interactions.Items);
    }

    // ---- writes ----

    [Fact]
    public void Update_ValidDraft_SavesNewFields()
    {
        NewService().Update(Receptionist(), CustomerId, Draft());

        Assert.Equal([CustomerId], _customers.Updated);
        Customer updated = _customers.FindById(CustomerId)!;
        Assert.Equal("Lê Thị Hoa", updated.FullName);
        Assert.Equal("0987654321", updated.Phone);
    }

    [Fact]
    public void Create_ValidDraft_AddsStandardCustomerCreatedNow()
    {
        int id = NewService().Create(Receptionist(), Draft());

        Customer added = Assert.Single(_customers.Added);
        Assert.Equal(101, id);
        Assert.Equal("Lê Thị Hoa", added.FullName);
        Assert.IsType<StandardTier>(added.Tier);
        Assert.Equal(new DateTime(2026, 11, 16, 9, 0, 0), added.CreatedAt);
    }

    [Fact]
    public void Create_PhoneAlreadyUsed_ThrowsBusinessRuleAndAddsNothing()
    {
        _customers.Duplicates = new CustomerDuplicates(true, false, false);

        Assert.Throws<BusinessRuleException>(() => NewService().Create(Receptionist(), Draft()));

        Assert.Empty(_customers.Added);
    }

    [Fact]
    public void Update_EmailAlreadyUsed_ThrowsBusinessRuleAndWritesNothing()
    {
        _customers.Duplicates = new CustomerDuplicates(false, true, false);

        Assert.Throws<BusinessRuleException>(() => NewService().Update(Receptionist(), CustomerId, Draft()));

        Assert.Empty(_customers.Updated);
    }

    [Fact]
    public void Update_UnknownCustomer_ThrowsBusinessRule()
    {
        var error = Assert.Throws<BusinessRuleException>(() => NewService().Update(Receptionist(), 99, Draft()));

        Assert.Equal("Không tìm thấy khách hàng 99.", error.Message);
    }

    [Fact]
    public void AddInteraction_ByReceptionist_RecordsActorAndClockTime()
    {
        NewService().AddInteraction(Receptionist(), CustomerId, ContactChannel.FrontDesk, "Xin thêm gối.");

        Interaction added = Assert.Single(_interactions.Items);
        Assert.Equal(ReceptionistId, added.EmployeeId);
        Assert.Equal(new DateTime(2026, 11, 16, 9, 0, 0), added.OccurredAt);
        Assert.Null(added.TicketId);
    }

    [Fact]
    public void AddInteraction_SystemChannel_ThrowsValidationAndAddsNothing()
    {
        Assert.Throws<ValidationException>(
            () => NewService().AddInteraction(Receptionist(), CustomerId, ContactChannel.System, "Tự ghi."));

        Assert.Empty(_interactions.Items);
    }

    // ---- 360 profile ----

    [Fact]
    public void GetProfile_MixedBookings_CountsAndSumsCheckedOutStaysOnly()
    {
        _bookings.Rows.Add(Booking(1, BookingStatus.CheckedOut, 2_500_000m));
        _bookings.Rows.Add(Booking(2, BookingStatus.CheckedOut, 1_200_000m));
        _bookings.Rows.Add(Booking(3, BookingStatus.CheckedIn, 5_000_000m));
        _bookings.Rows.Add(Booking(4, BookingStatus.Cancelled, 900_000m));

        CustomerProfile profile = NewService().GetProfile(CustomerId);

        Assert.Equal(2, profile.StayCount);
        Assert.Equal(3_700_000m, profile.TotalSpent);
    }

    [Fact]
    public void GetProfile_ManualAndSystemInteractions_AsksNamesOnceAndLeavesSystemWithoutName()
    {
        _employees.Names[ReceptionistId] = "Phạm Thu Lan";
        _interactions.Items.Add(NewInteraction(ContactChannel.Phone, ReceptionistId, ticketId: null));
        _interactions.Items.Add(NewInteraction(ContactChannel.Email, ReceptionistId, ticketId: null));
        _interactions.Items.Add(NewInteraction(ContactChannel.System, employeeId: null, ticketId: 7));

        CustomerProfile profile = NewService().GetProfile(CustomerId);

        Assert.Equal([ReceptionistId], Assert.Single(_employees.Requests));
        Assert.Equal(["Phạm Thu Lan", "Phạm Thu Lan", null], profile.Interactions.Select(row => row.EmployeeName));
    }

    private CustomerService NewService()
    {
        return new CustomerService(
            _customers, _bookings, _campaigns, _interactions, _points, _tickets, _employees,
            new FakeUnitOfWork(), new FixedClock(CustomerTestData.Now));
    }

    private static Interaction NewInteraction(ContactChannel channel, int? employeeId, int? ticketId)
    {
        return new Interaction(1, CustomerId, channel, "Liên hệ khách.", CustomerTestData.Now, employeeId, ticketId);
    }

    private static CustomerDraft Draft()
    {
        return new CustomerDraft(
            "Lê Thị Hoa", "0987654321", "hoa.le@example.com", "001199008877", Customer.VietnameseNationality,
            null, true, string.Empty);
    }

    private static BookingRow Booking(int id, BookingStatus status, decimal amount)
    {
        return new BookingRow(
            id, CustomerId, "Nguyễn Văn An", 1, "305", "Deluxe đôi",
            new DateTime(2026, 11, 1), new DateTime(2026, 11, 3), 2, amount / 2, amount, status);
    }

    private static Employee Manager()
    {
        return new Manager(2, "Trần Thị Mai", "0901000002", "mai@hotel.example", "quanly", "hash", "salt", Office());
    }

    private static Employee Receptionist()
    {
        return new Receptionist(
            ReceptionistId, "Phạm Thu Lan", "0901000003", "lan@hotel.example", "letan", "hash", "salt", Office());
    }

    private static Employee Agent()
    {
        return new Agent(4, "Nguyễn Văn Bình", "0901000004", "binh@hotel.example", "binh", "hash", "salt", Office());
    }

    private static Department Office()
    {
        return new Department(1, "GUEST", "Quan hệ khách hàng");
    }
}
