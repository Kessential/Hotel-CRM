using HotelCRM.Domain.Staff;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Departments kept in memory for the tests of EmployeeService. Code and name are compared exactly, like the
/// UNIQUE columns of <c>departments</c>. Writes are recorded.
/// </summary>
internal sealed class FakeDepartmentRepository : IDepartmentRepository
{
    private readonly Dictionary<int, Department> _departments = new();

    /// <summary>Departments passed to <see cref="Add"/> or <see cref="Update"/>, in order.</summary>
    public List<Department> Saved { get; } = new();

    /// <summary>Stores a department that already has an Id.</summary>
    public void Put(Department department)
    {
        _departments[department.Id] = department;
    }

    public Department? FindByCode(string code) => _departments.Values.FirstOrDefault(d => d.Code == code);

    public Department? FindById(int id) => _departments.GetValueOrDefault(id);

    public Department? FindByName(string name) => _departments.Values.FirstOrDefault(d => d.Name == name);

    public IReadOnlyList<Department> GetAll() => _departments.Values.OrderBy(d => d.Id).ToList();

    public int Add(Department department)
    {
        Saved.Add(department);
        int id = _departments.Keys.DefaultIfEmpty(0).Max() + 1;
        _departments[id] = department;
        return id;
    }

    public void Update(Department department)
    {
        Saved.Add(department);
        _departments[department.Id] = department;
    }
}
