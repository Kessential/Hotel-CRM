using HotelCRM.BLL.Queries;
using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Surveys;
using HotelCRM.Domain.Tickets;
using HotelCRM.Tests.Fakes;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// Faults found by hand on 22 and 23/12/2026, on the seed: ticket and survey searches that missed text typed without
/// accents (C10, C04), tickets of a locked agent (B14), repeated phone or email of an employee (B15). Expected Ids read
/// by hand from seed.sql.
/// </summary>
public class CustomerCareReviewFixTests
{
    [Theory]
    [InlineData("Điều hòa")]
    [InlineData("điều hòa")]
    [InlineData("dieu hoa")]
    public void Search_TitleKeyword_IgnoresCaseAndAccents(string keyword)
    {
        // Arrange: tickets 1 "Điều hòa phòng 502 không mát" and 40 "Điều hòa kêu to về đêm".
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        TicketRepository tickets = CustomerCareTestRows.NewTicketRepository(unitOfWork);

        // Act
        TicketSearchResult<TicketMatch> result = tickets.Search(
            new TicketFilter(Keyword: keyword), [], new DateTime(2026, 12, 5), new PageRequest(1, 10, "id"));

        // Assert
        Assert.Equal([1, 40], result.Rows.Items.Select(match => match.Ticket.Id));
    }

    [Fact]
    public void GetLockedHolders_LockedAgentWithOpenTickets_IsListedAndLeavesTheAssignmentList()
    {
        // Arrange: Cường (6) holds 32 and 40; Khoa (9), locked in the seed, holds nothing unfinished.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var employees = new EmployeeRepository(unitOfWork);
        TicketRepository tickets = CustomerCareTestRows.NewTicketRepository(unitOfWork);
        Employee cuong = employees.FindById(6)!;
        cuong.SetActive(false, actorId: 1);
        employees.Update(cuong);

        // Act
        AgentLoadRow holder = Assert.Single(tickets.GetLockedHolders());

        // Assert
        Assert.Equal((6, 2), (holder.AgentId, holder.ActiveCount));
        Assert.DoesNotContain(tickets.GetAgentLoads(), agent => agent.AgentId == 6);
    }

    [Fact]
    public void FindContactClashes_PhoneAndEmailOfAnother_AreTakenButNotOnesOwn()
    {
        // Arrange: Bình (5) has 0901000005 and binh@hotel.example.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var employees = new EmployeeRepository(unitOfWork);

        // Act, Assert
        Assert.Equal((true, true), employees.FindContactClashes("0901000005", "BINH@hotel.example", exceptId: 0));
        Assert.Equal((false, false), employees.FindContactClashes("0901000005", "binh@hotel.example", exceptId: 5));
    }

    [Fact]
    public void EnsureContactFree_BothTaken_NamesBoth()
    {
        // Arrange
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        Employee binh = new EmployeeRepository(unitOfWork).FindById(5)!;

        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => binh.EnsureContactFree(phoneTaken: true, emailTaken: true));

        // Assert
        Assert.Equal("Đã có nhân viên khác dùng số điện thoại, email này.", exception.Message);
    }

    [Fact]
    public void SaveEmployee_PhoneOfAnotherEmployee_IsRefusedAndSavesNothing()
    {
        // Arrange: the administrator gives Cường (6, 0901000006) the phone number of Bình (5).
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var employees = new EmployeeRepository(unitOfWork);
        var service = new EmployeeService(
            employees,
            new DepartmentRepository(unitOfWork),
            CustomerCareTestRows.NewTicketRepository(unitOfWork),
            unitOfWork,
            new FixedClock(new DateTime(2026, 12, 22, 9, 0, 0)),
            new BusinessSettings(TicketTestData.MaxActive, TicketTestData.ReopenDays),
            TicketTestData.Factories().Values.ToList());
        Employee admin = employees.FindById(1)!;
        var draft = new EmployeeDraft(
            6, "Lê Văn Cường", "cuong", "0901000005", "cuong@hotel.example", EmployeeRole.Agent, 3, Password: null);

        // Act
        var exception = Assert.Throws<BusinessRuleException>(() => service.SaveEmployee(admin, draft));

        // Assert
        Assert.Equal("Đã có nhân viên khác dùng số điện thoại này.", exception.Message);
        Assert.Equal("0901000006", employees.FindById(6)!.Phone);
    }

    [Fact]
    public void GetPending_NameWithoutAccents_FindsTheSurvey()
    {
        // Arrange: survey 39 waits for Lê Thị Thu Trang.
        using var database = new TestDatabase();
        using UnitOfWork unitOfWork = database.CreateUnitOfWork();
        var service = new SurveyService(
            new SurveyRepository(unitOfWork),
            new SurveyCriterionRepository(unitOfWork),
            new StayLookup(new RoomRepository(unitOfWork), new BookingRepository(unitOfWork)),
            new CustomerDirectory(new CustomerRepository(unitOfWork)),
            new EmployeeRepository(unitOfWork),
            unitOfWork,
            new FixedClock(new DateTime(2026, 12, 22, 9, 0, 0)));
        Employee an = new EmployeeRepository(unitOfWork).FindById(4)!;

        // Act
        IReadOnlyList<SurveyRow> rows = service.GetPending(an, new SurveyFilter(SurveyStatus.Pending, "le thi thu trang"));

        // Assert
        Assert.Equal([39], rows.Select(row => row.Survey.Id));
    }

    [Theory]
    [InlineData("Đỗ Minh Khang", "do minh khang")]
    [InlineData("ĐẶNG THU PHƯƠNG", "dang thu phuong")]
    [InlineData("503", "503")]
    public void Fold_VietnameseText_DropsAccentsAndCase(string text, string expected)
    {
        Assert.Equal(expected, SearchText.Fold(text));
    }
}
