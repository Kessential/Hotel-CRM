using HotelCRM.BLL.Queries;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Tests.Fakes;
using HotelCRM.Tests.Tickets;

namespace HotelCRM.Tests.Staff;

/// <summary>
/// <see cref="EmployeeDirectory"/> on a fake repository (P3-M6): the whole list goes to the repository in one call
/// and the names come back as read. Not one of the ten unit cases of PLAN 5.8.
/// </summary>
public class EmployeeDirectoryTests
{
    [Fact]
    public void GetNames_ListOfIds_AsksTheRepositoryOnceAndReturnsItsNames()
    {
        // Arrange: An (4) and Bình (5) are stored; 99 is not.
        var employees = new FakeEmployeeRepository();
        employees.Put(TicketTestData.An());
        employees.Put(TicketTestData.Binh());
        IEmployeeDirectory directory = new EmployeeDirectory(employees);

        // Act: 4 is repeated, as when one employee wrote several rows of a grid.
        IReadOnlyDictionary<int, string> names = directory.GetNames([4, 99, 5, 4]);

        // Assert
        Assert.Equal([[4, 99, 5, 4]], employees.NameRequests);
        Assert.Equal(2, names.Count);
        Assert.Equal("Nguyễn Văn An", names[4]);
        Assert.Equal("Trần Văn Bình", names[5]);
    }
}
