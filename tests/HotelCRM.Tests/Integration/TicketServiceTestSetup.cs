using HotelCRM.BLL.Services;
using HotelCRM.DAL.Repositories;
using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// The ticket service on a temporary database, wired as <c>Program.cs</c> will wire it. The TV2 subsystem
/// stays faked until <c>CustomerDirectory</c> and <c>StayLookup</c> read SQLite. The employees are the seed
/// accounts of P2.
/// </summary>
internal static class TicketServiceTestSetup
{
    public const int AdminId = 1;
    public const int ReceptionistId = 3;

    /// <summary>The clock of these tests: 22/11/2026 09:00.</summary>
    public static readonly DateTime Now = new(2026, 11, 22, 9, 0, 0);

    public static TicketService NewService(UnitOfWork unitOfWork)
    {
        var customers = new FakeCustomerDirectory();
        customers.Add(CustomerCareTestRows.CustomerId, TicketTestData.Standard);
        return new TicketService(
            CustomerCareTestRows.NewTicketRepository(unitOfWork),
            new EmployeeRepository(unitOfWork),
            new DepartmentRepository(unitOfWork),
            TicketTestData.Factories(),
            Array.Empty<ITicketObserver>(),
            customers,
            new FakeStayLookup(),
            unitOfWork,
            new FixedClock(Now),
            new BusinessSettings(TicketTestData.MaxActive, TicketTestData.ReopenDays));
    }

    /// <summary>A seed account, loaded as the app loads the logged-in employee.</summary>
    public static Employee Account(UnitOfWork unitOfWork, int employeeId)
    {
        return new EmployeeRepository(unitOfWork).FindById(employeeId)!;
    }
}
