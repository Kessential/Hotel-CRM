namespace HotelCRM.Domain.Staff;

/// <summary>
/// Reads departments (<c>departments</c>). Implemented by the DAL (DepartmentRepository). A ticket names its
/// handling department by code (<c>HandlingDepartmentCode</c>), not by Id, because the code is fixed and the Id
/// is given by SQLite.
/// </summary>
public interface IDepartmentRepository
{
    /// <summary>Returns the department with the given code (GUEST, HOUSE, ENG, FRONT), or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Department? FindByCode(string code);
}
