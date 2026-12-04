namespace HotelCRM.Domain.Staff;

/// <summary>
/// Reads and writes departments (<c>departments</c>). Implemented by the DAL (DepartmentRepository). A ticket names its
/// handling department by code (<c>HandlingDepartmentCode</c>), not by Id, because the code is fixed and the Id
/// is given by SQLite.
/// </summary>
public interface IDepartmentRepository
{
    /// <summary>Returns the department with the given code (GUEST, HOUSE, ENG, FRONT), or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Department? FindByCode(string code);

    /// <summary>Returns the department with the given Id, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Department? FindById(int id);

    /// <summary>Returns the department with exactly the given name (as the UNIQUE column compares it), or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Department? FindByName(string name);

    /// <summary>Returns every department, ordered by Id (the order they were added).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Department> GetAll();

    /// <summary>Saves a new department and returns the Id given by SQLite; <paramref name="department"/> keeps Id 0.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database refused the row or could not be written.</exception>
    int Add(Department department);

    /// <summary>Saves the name of a department (the only column that can change, <see cref="Department.Rename"/>).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database refused the row or could not be written.</exception>
    void Update(Department department);
}
