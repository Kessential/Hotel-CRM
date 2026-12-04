using HotelCRM.Domain.Staff;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Employees kept in memory for the tests of EmployeeService and AuthService. Like the real repository, the
/// username lookup ignores case (<c>employees.Username COLLATE NOCASE</c>), and <see cref="Add"/> leaves the
/// given object at Id 0. It counts lookups and records writes, so a test can check that a refused call read
/// and wrote nothing.
/// </summary>
internal sealed class FakeEmployeeRepository : IEmployeeRepository
{
    private readonly Dictionary<int, Employee> _employees = new();
    private readonly Dictionary<int, int> _activeTickets = new();

    /// <summary>Employees passed to <see cref="Add"/> or <see cref="Update"/>, in order.</summary>
    public List<Employee> Saved { get; } = new();

    /// <summary>Number of calls to any read method.</summary>
    public int Lookups { get; private set; }

    /// <summary>Stores an employee that already has an Id, with the active tickets they hold.</summary>
    public void Put(Employee employee, int activeTickets = 0)
    {
        _employees[employee.Id] = employee;
        _activeTickets[employee.Id] = activeTickets;
    }

    /// <summary>The employee stored under an Id now (after any Update).</summary>
    public Employee Get(int id) => _employees[id];

    public Employee? FindById(int id)
    {
        Lookups++;
        return _employees.GetValueOrDefault(id);
    }

    public Employee? FindByUsername(string username)
    {
        Lookups++;
        return _employees.Values.FirstOrDefault(e => string.Equals(e.Username, username, StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<Employee> GetByDepartment(int departmentId)
    {
        Lookups++;
        return _employees.Values.Where(e => e.Department.Id == departmentId).OrderBy(e => e.Id).ToList();
    }

    public IReadOnlyList<StaffWorkload> GetWorkloads()
    {
        Lookups++;
        return _employees.Values
            .OrderBy(e => e.Id)
            .Select(e => new StaffWorkload(e.Id, e.Department.Id, e.IsActive, _activeTickets.GetValueOrDefault(e.Id)))
            .ToList();
    }

    public int Add(Employee employee)
    {
        Saved.Add(employee);
        int id = _employees.Count == 0 ? 1 : _employees.Keys.Max() + 1;
        _employees[id] = employee;
        return id;
    }

    public void Update(Employee employee)
    {
        Saved.Add(employee);
        _employees[employee.Id] = employee;
    }
}
