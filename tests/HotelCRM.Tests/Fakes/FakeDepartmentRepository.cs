using HotelCRM.Domain.Staff;

namespace HotelCRM.Tests.Fakes;

/// <summary>A department table with no row: the unit tests of the ticket service never route by department.</summary>
internal sealed class FakeDepartmentRepository : IDepartmentRepository
{
    public Department? FindByCode(string code)
    {
        return null;
    }
}
