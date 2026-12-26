using HotelCRM.BLL.Factories;
using HotelCRM.BLL.Security;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC01 (extension), F1.2: departments, employees and accounts on frm101. The administrator adds, edits,
/// locks and unlocks; the manager only reads (Q6, <c>04-quy-tac.md</c> section 1.2). Every method checks the
/// permission on its first line, before any lookup and before the transaction.
/// </summary>
public sealed class EmployeeService
{
    private readonly IEmployeeRepository _employees;
    private readonly IDepartmentRepository _departments;
    private readonly ITicketRepository _tickets;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly BusinessSettings _settings;
    private readonly IReadOnlyCollection<TicketFactory> _ticketFactories;

    /// <summary>Creates the service on the request's repositories and unit of work.</summary>
    /// <param name="ticketFactories">
    /// The registered ticket kinds (the table Program.cs builds); each one names the department that handles
    /// it, so the "Xử lý loại phiếu" column needs no list of its own.
    /// </param>
    public EmployeeService(
        IEmployeeRepository employees,
        IDepartmentRepository departments,
        ITicketRepository tickets,
        IUnitOfWork unitOfWork,
        IClock clock,
        BusinessSettings settings,
        IReadOnlyCollection<TicketFactory> ticketFactories)
    {
        _employees = employees;
        _departments = departments;
        _tickets = tickets;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _settings = settings;
        _ticketFactories = ticketFactories;
    }

    /// <summary>
    /// frm101, list of departments:
    /// 1. <c>actor.EnsureCanViewStaff()</c>;
    /// 2. reads the departments and, in one query, every employee with the tickets they hold;
    /// 3. adds the figures up per department.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not see the employee list (front desk, agent).</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<DepartmentSummary> GetDepartments(Employee actor)
    {
        actor.EnsureCanViewStaff();

        IReadOnlyList<Department> departments = _departments.GetAll();
        ILookup<int, StaffWorkload> workloads = _employees.GetWorkloads().ToLookup(w => w.DepartmentId);
        return departments.Select(d => Summarize(d, workloads[d.Id].ToList())).ToList();
    }

    /// <summary>
    /// frm101, detail page of one department:
    /// 1. <c>actor.EnsureCanViewStaff()</c>;
    /// 2. finds the department;
    /// 3. reads its employees, the workload of every employee (one query) and the active tickets of the department;
    /// 4. builds the figures, the employee rows and the ticket rows; overdue is judged at the time of the clock.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not see the employee list.</exception>
    /// <exception cref="BusinessRuleException">No department has this Id.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public DepartmentStaff GetEmployees(Employee actor, int departmentId)
    {
        actor.EnsureCanViewStaff();

        Department department = FindDepartment(departmentId);
        IReadOnlyList<Employee> employees = _employees.GetByDepartment(departmentId);
        List<StaffWorkload> workloads = _employees.GetWorkloads().Where(w => w.DepartmentId == departmentId).ToList();
        IReadOnlyList<SupportTicket> tickets = _tickets.GetActiveByDepartment(departmentId);

        Dictionary<int, int> activeCounts = workloads.ToDictionary(w => w.EmployeeId, w => w.ActiveTicketCount);
        Dictionary<int, string> names = employees.ToDictionary(e => e.Id, e => e.FullName);
        DateTime now = _clock.Now;

        var rows = employees
            .Select(e => new StaffRow(
                e,
                activeCounts.GetValueOrDefault(e.Id),
                // Display only: tickets are assigned to agents alone (Q2), so only they show "n / max".
                e.Role == EmployeeRole.Agent))
            .ToList();
        var ticketRows = tickets
            .Select(t => new HeldTicketRow(
                t.Id,
                t.Title,
                names.GetValueOrDefault(t.AssignedAgentId!.Value, string.Empty),
                t.State.Name,
                t.State.DisplayName,
                t.DueAt,
                t.IsOverdue(now)))
            .ToList();

        return new DepartmentStaff(Summarize(department, workloads), rows, ticketRows, _settings.MaxActiveTickets);
    }

    /// <summary>
    /// F1.2.1: adds a department (<paramref name="id"/> null) or renames one. In one transaction:
    /// 1. <c>actor.EnsureCanManageStaff()</c> (before the transaction);
    /// 2. builds the new department, or finds the existing one and renames it (its code never changes);
    /// 3. looks up the departments with the same code and the same name, and lets
    ///    <see cref="Department.EnsureUnique"/> decide;
    /// 4. saves.
    /// </summary>
    /// <returns>The saved department with its Id, code and name as stored (the code in upper case).</returns>
    /// <exception cref="AuthorizationException">The actor is not an administrator.</exception>
    /// <exception cref="ValidationException">Code or name is empty.</exception>
    /// <exception cref="BusinessRuleException">The department does not exist, or the code or name is taken.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public Department SaveDepartment(Employee actor, int? id, string code, string name)
    {
        actor.EnsureCanManageStaff();

        return _unitOfWork.Execute(() =>
        {
            Department department;
            if (id is int existingId)
            {
                department = FindDepartment(existingId);
                department.Rename(name);
            }
            else
            {
                department = new Department(0, code, name);
            }

            department.EnsureUnique(_departments.FindByCode(department.Code), _departments.FindByName(department.Name));

            if (id is null)
            {
                int newId = _departments.Add(department);
                return new Department(newId, department.Code, department.Name);
            }

            _departments.Update(department);
            return department;
        });
    }

    /// <summary>
    /// F1.2.2, F1.2.3: adds an employee (<see cref="EmployeeDraft.Id"/> null) or edits one. In one transaction:
    /// 1. <c>actor.EnsureCanManageStaff()</c> (before the transaction);
    /// 2. finds the department, and the employee when editing;
    /// 3. password: required and checked for a new employee; when editing, an empty one keeps the stored hash;
    ///    a typed one is checked and hashed with a new salt;
    /// 4. builds the employee as the subclass of the chosen role (its constructor checks name, phone, email);
    ///    the Id and the lock of an edited employee are kept;
    /// 5. looks up the account with the same username for <see cref="Employee.EnsureUsernameFree"/> and the employees
    ///    with the same phone or email for <see cref="Employee.EnsureContactFree"/>; when editing, looks up the tickets
    ///    the employee holds for <see cref="Employee.EnsureCanChangeRoleTo"/>;
    /// 6. saves.
    /// </summary>
    /// <returns>Id of the saved employee.</returns>
    /// <exception cref="AuthorizationException">The actor is not an administrator.</exception>
    /// <exception cref="ValidationException">A field is missing or malformed, or the password is too short.</exception>
    /// <exception cref="BusinessRuleException">
    /// The employee or department does not exist, the username, phone or email is taken, or the role changes on the
    /// actor's own account or on an agent who still holds tickets.
    /// </exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public int SaveEmployee(Employee actor, EmployeeDraft draft)
    {
        actor.EnsureCanManageStaff();

        return _unitOfWork.Execute(() =>
        {
            Department department = FindDepartment(draft.DepartmentId);
            Employee? existing = draft.Id is int existingId ? FindEmployee(existingId) : null;

            string passwordHash;
            string salt;
            if (existing is not null && string.IsNullOrEmpty(draft.Password))
            {
                passwordHash = existing.PasswordHash;
                salt = existing.Salt;
            }
            else
            {
                Employee.EnsureValidNewPassword(draft.Password);
                salt = PasswordHasher.GenerateSalt();
                passwordHash = PasswordHasher.Hash(draft.Password!, salt);
            }

            Employee employee = Build(
                draft.Role,
                existing?.Id ?? 0,
                draft.FullName,
                draft.Phone,
                draft.Email,
                draft.Username,
                passwordHash,
                salt,
                department,
                existing?.IsActive ?? true);

            employee.EnsureUsernameFree(_employees.FindByUsername(employee.Username));
            (bool phoneTaken, bool emailTaken) = _employees.FindContactClashes(employee.Phone, employee.Email, employee.Id);
            employee.EnsureContactFree(phoneTaken, emailTaken);
            if (existing is null)
            {
                return _employees.Add(employee);
            }

            int activeTickets = _employees.GetWorkloads()
                .Where(w => w.EmployeeId == existing.Id)
                .Sum(w => w.ActiveTicketCount);
            existing.EnsureCanChangeRoleTo(draft.Role, activeTickets, actor.Id);
            _employees.Update(employee);
            return employee.Id;
        });
    }

    /// <summary>
    /// F1.2.4: locks or unlocks an account. In one transaction:
    /// 1. <c>actor.EnsureCanManageStaff()</c> (before the transaction);
    /// 2. finds the employee;
    /// 3. <see cref="Employee.SetActive"/> decides (nobody locks their own account);
    /// 4. saves. Tickets assigned to a locked employee stay assigned.
    /// </summary>
    /// <returns>The employee, for the success message.</returns>
    /// <exception cref="AuthorizationException">The actor is not an administrator.</exception>
    /// <exception cref="BusinessRuleException">The employee does not exist, or the actor locks their own account.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public Employee SetActive(Employee actor, int employeeId, bool isActive)
    {
        actor.EnsureCanManageStaff();

        return _unitOfWork.Execute(() =>
        {
            Employee employee = FindEmployee(employeeId);
            employee.SetActive(isActive, actor.Id);
            _employees.Update(employee);
            return employee;
        });
    }

    private DepartmentSummary Summarize(Department department, IReadOnlyCollection<StaffWorkload> workloads)
    {
        List<string> handled = _ticketFactories
            .Where(f => f.HandlingDepartmentCode == department.Code)
            .Select(f => f.DisplayName)
            .ToList();
        return new DepartmentSummary(
            department,
            handled,
            workloads.Count,
            workloads.Count(w => w.IsActive),
            workloads.Sum(w => w.ActiveTicketCount));
    }

    private Department FindDepartment(int id)
    {
        return _departments.FindById(id) ?? throw new BusinessRuleException($"Không tìm thấy phòng ban {id}.");
    }

    private Employee FindEmployee(int id)
    {
        return _employees.FindById(id) ?? throw new BusinessRuleException($"Không tìm thấy nhân viên {id}.");
    }

    // The role is the subclass, so editing the role builds a new object of the chosen subclass with the same Id.
    // The four roles are fixed by the CHECK on employees.Role and by the permission matrix, so this switch is not
    // an extension point; it mirrors the one in EmployeeRepository that rebuilds a stored employee.
    private static Employee Build(
        EmployeeRole role,
        int id,
        string fullName,
        string phone,
        string email,
        string username,
        string passwordHash,
        string salt,
        Department department,
        bool isActive)
    {
        return role switch
        {
            EmployeeRole.Administrator => new Administrator(
                id, fullName, phone, email, username, passwordHash, salt, department, isActive),
            EmployeeRole.Manager => new Manager(
                id, fullName, phone, email, username, passwordHash, salt, department, isActive),
            EmployeeRole.Receptionist => new Receptionist(
                id, fullName, phone, email, username, passwordHash, salt, department, isActive),
            EmployeeRole.Agent => new Agent(
                id, fullName, phone, email, username, passwordHash, salt, department, isActive),
            // A value outside the enum comes only from a form sent by hand.
            _ => throw new ValidationException("Cần chọn vai trò."),
        };
    }
}
