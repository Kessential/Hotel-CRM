using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.GUI.Tickets;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F1.2 / UC01 (extension): departments → employees, Master-Detail (09-giao-dien.md 3.3). Without <c>?id=</c> the
/// page lists the departments; with it, it shows one department with its figures and two tabs. The administrator
/// adds, edits, locks and unlocks; the manager reads, with the buttons locked and a line saying why.
/// </summary>
/// <remarks>
/// The page has several forms (department, employee, lock). Each handler binds only its own form as a handler
/// parameter with its own prefix, so the required fields of the forms that were not sent are not checked.
/// </remarks>
public sealed class frm101_dm_staffModel : PageModel
{
    /// <summary>Line under the page header when the buttons are locked (09-giao-dien.md 3.3).</summary>
    public const string LockedReason = "Chỉ Quản trị hệ thống thêm, sửa phòng ban, nhân viên và tài khoản.";

    private readonly EmployeeService _staff;
    private readonly IClock _clock;

    /// <summary>Creates the page with the request's EmployeeService.</summary>
    public frm101_dm_staffModel(EmployeeService staff, IClock clock)
    {
        _staff = staff;
        _clock = clock;
    }

    /// <summary>Every department with its figures: the Master table, and the department list of the employee form.</summary>
    public IReadOnlyList<DepartmentSummary> Departments { get; private set; } = [];

    /// <summary>The department shown on the detail page (<c>?id=</c>), or null on the list.</summary>
    public DepartmentStaff? Detail { get; private set; }

    /// <summary>
    /// Whether the add, edit, lock buttons are enabled: asked from the employee's own permission (Q6). Only the
    /// second barrier; EmployeeService checks again.
    /// </summary>
    public bool CanManage { get; private set; }

    /// <summary>The logged-in employee, whose own row has no "Khóa" (the Domain refuses to lock oneself).</summary>
    public int ActorId { get; private set; }

    /// <summary>Fields of the add/edit department modal.</summary>
    public DepartmentInput DepartmentForm { get; set; } = new();

    /// <summary>Fields of the add/edit employee modal.</summary>
    public EmployeeInput EmployeeForm { get; set; } = new();

    /// <summary>Fields of the lock and unlock modals.</summary>
    public ActiveInput ActiveForm { get; set; } = new();

    /// <summary>
    /// The list (<paramref name="id"/> null) or the detail page of one department. A refusal (front desk, agent,
    /// unknown department) goes back to the parent page with the toast: home for the list, the list for a detail.
    /// </summary>
    public IActionResult OnGet(int? id)
    {
        return ErrorHandler.Run(this, () => ShowPage(id), () => id is null
            ? RedirectToPage("/frm001_main")
            : RedirectToPage("/frm101_dm_staff", new { id = (int?)null }));
    }

    /// <summary>
    /// "Thêm phòng ban" (list) or "Sửa phòng ban" (detail) → <see cref="EmployeeService.SaveDepartment"/>; a
    /// new department goes back to the list, an edited one to its detail page.
    /// </summary>
    public IActionResult OnPostSaveDepartment(int? id, [Bind(Prefix = nameof(DepartmentForm))] DepartmentInput departmentForm)
    {
        DepartmentForm = departmentForm;
        return ErrorHandler.Run(this, () =>
        {
            if (!ModelState.IsValid)
            {
                return ShowPage(id);
            }

            Department saved = _staff.SaveDepartment(
                HttpContext.GetActor(), departmentForm.Id, departmentForm.Code ?? "", departmentForm.Name ?? "");
            TempData[ToastKeys.Success] = departmentForm.Id is null
                ? $"Đã thêm phòng ban {saved.Code}."
                : $"Đã lưu phòng ban {saved.Name}.";
            return RedirectToPage("/frm101_dm_staff", new { id = departmentForm.Id is null ? (int?)null : saved.Id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>"Thêm nhân viên" or "Sửa" on a row → <see cref="EmployeeService.SaveEmployee"/>; back to the department.</summary>
    public IActionResult OnPostSaveEmployee(int? id, [Bind(Prefix = nameof(EmployeeForm))] EmployeeInput employeeForm)
    {
        EmployeeForm = employeeForm;
        return ErrorHandler.Run(this, () =>
        {
            CheckEmployeeForm(employeeForm);
            if (!ModelState.IsValid)
            {
                return ShowPage(id);
            }

            _staff.SaveEmployee(HttpContext.GetActor(), new EmployeeDraft(
                employeeForm.Id,
                employeeForm.FullName ?? "",
                employeeForm.Username ?? "",
                employeeForm.Phone ?? "",
                employeeForm.Email ?? "",
                employeeForm.Role!.Value,
                employeeForm.DepartmentId!.Value,
                employeeForm.Password));
            TempData[ToastKeys.Success] = employeeForm.Id is null
                ? $"Đã thêm nhân viên {employeeForm.FullName!.Trim()}."
                : $"Đã lưu nhân viên {employeeForm.FullName!.Trim()}.";
            return RedirectToPage("/frm101_dm_staff", new { id = employeeForm.DepartmentId });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>"Khóa" / "Mở khóa" on a row → <see cref="EmployeeService.SetActive"/>; back to the department.</summary>
    public IActionResult OnPostSetActive(int? id, [Bind(Prefix = nameof(ActiveForm))] ActiveInput activeForm)
    {
        ActiveForm = activeForm;
        return ErrorHandler.Run(this, () =>
        {
            if (!ModelState.IsValid)
            {
                return ShowPage(id);
            }

            Employee employee = _staff.SetActive(HttpContext.GetActor(), activeForm.EmployeeId!.Value, activeForm.IsActive);
            TempData[ToastKeys.Success] = activeForm.IsActive
                ? $"Đã mở khóa tài khoản {employee.FullName}."
                : $"Đã khóa tài khoản {employee.FullName}.";
            return RedirectToPage("/frm101_dm_staff", new { id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>Text of the "Phiếu đang giữ" cell: "3 / 5" for an agent, "—" for the other roles.</summary>
    public string HeldText(StaffRow row)
    {
        return row.HoldsTickets
            ? $"{Fmt.Number(row.ActiveTicketCount)} / {Fmt.Number(Detail!.MaxActiveTickets)}"
            : "—";
    }

    /// <summary>The kinds of ticket a department handles, e.g. "Khiếu nại", or "—".</summary>
    public static string HandledText(DepartmentSummary summary)
    {
        return summary.HandledTicketTypes.Count == 0 ? "—" : string.Join(", ", summary.HandledTicketTypes);
    }

    /// <summary>Badge of a role; the colour only repeats the text.</summary>
    public static StatusBadge RoleBadge(EmployeeRole role)
    {
        Tone tone = role switch
        {
            EmployeeRole.Administrator => Tone.Accent,
            EmployeeRole.Manager => Tone.Info,
            EmployeeRole.Agent => Tone.Success,
            _ => Tone.Neutral,
        };
        return new StatusBadge(RoleNames.Of(role), tone);
    }

    /// <summary>Badge of an account: "Hoạt động" or "Đã khóa".</summary>
    public static StatusBadge AccountBadge(Employee employee)
    {
        return employee.IsActive ? new StatusBadge("Hoạt động", Tone.Success) : new StatusBadge("Đã khóa", Tone.Danger);
    }

    /// <summary>Badge of an active ticket state: Mới (blue), Đang xử lý (amber).</summary>
    public static StatusBadge StateBadge(HeldTicketRow ticket)
    {
        return new StatusBadge(ticket.StateDisplayName, ticket.State == OpenState.StateName ? Tone.Info : Tone.Warning);
    }

    /// <summary>Badge of the SLA deadline, worded as on frm103 and frm104: "Còn 3 giờ", "Quá hạn 2 ngày".</summary>
    public StatusBadge SlaBadge(HeldTicketRow ticket)
    {
        return TicketBadges.Due(ticket.DueAt, _clock.Now, ticket.IsOverdue);
    }

    /// <summary>Values the "Sửa" button of a row puts in the employee modal (form.js); the password stays empty.</summary>
    public static string EditValues(Employee employee)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["EmployeeForm.Id"] = employee.Id.ToString(),
            ["EmployeeForm.FullName"] = employee.FullName,
            ["EmployeeForm.Username"] = employee.Username,
            ["EmployeeForm.Phone"] = employee.Phone,
            ["EmployeeForm.Email"] = employee.Email,
            ["EmployeeForm.Role"] = employee.Role.ToString(),
            ["EmployeeForm.DepartmentId"] = employee.Department.Id.ToString(),
        });
    }

    /// <summary>Values the "Khóa"/"Mở khóa" button puts in its modal: the employee and the new state.</summary>
    public static string ActiveValues(Employee employee, bool isActive)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["ActiveForm.EmployeeId"] = employee.Id.ToString(),
            ["ActiveForm.IsActive"] = isActive ? "true" : "false",
        });
    }

    /// <summary>Values of "Sửa phòng ban" (detail page); the code is shown read-only.</summary>
    public static string DepartmentValues(Department department)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["DepartmentForm.Id"] = department.Id.ToString(),
            ["DepartmentForm.Code"] = department.Code,
            ["DepartmentForm.Name"] = department.Name,
        });
    }

    /// <summary>Default of "Thêm nhân viên": the department on screen.</summary>
    public string NewEmployeeValues()
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["EmployeeForm.DepartmentId"] = Detail!.Summary.Department.Id.ToString(),
        });
    }

    /// <summary>Title of the lock or unlock modal after a refused POST: names the employee again.</summary>
    public string ActiveTitle(bool isActive)
    {
        string? name = Detail?.Employees.FirstOrDefault(r => r.Employee.Id == ActiveForm.EmployeeId)?.Employee.FullName;
        string verb = isActive ? "Mở khóa" : "Khóa";
        return name is null ? $"{verb} tài khoản?" : $"{verb} tài khoản {name}?";
    }

    private IActionResult ShowPage(int? id)
    {
        Employee actor = HttpContext.GetActor();
        Departments = _staff.GetDepartments(actor);
        Detail = id is int departmentId ? _staff.GetEmployees(actor, departmentId) : null;
        CanManage = actor.CanManageStaff();
        ActorId = actor.Id;
        return Page();
    }

    // After a refused POST the modal opens again over the page, so the page's data is loaded again. That load is
    // refused too when the employee may not even read the page (a request sent by hand): then go home.
    private IActionResult ShowPageAfterRefusal(int? id)
    {
        return ErrorHandler.Run(this, () => ShowPage(id), () => RedirectToPage("/frm001_main"));
    }

    // Page-side checks that attributes cannot express; phone and email use the same functions as the Domain
    // (Person), so the page and the Domain never disagree.
    private void CheckEmployeeForm(EmployeeInput input)
    {
        if (!string.IsNullOrWhiteSpace(input.Phone) && !Person.IsValidPhone(input.Phone.Trim()))
        {
            ModelState.AddModelError($"{nameof(EmployeeForm)}.{nameof(input.Phone)}",
                "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0.");
        }

        if (!string.IsNullOrWhiteSpace(input.Email) && !Person.IsValidEmail(input.Email.Trim()))
        {
            ModelState.AddModelError($"{nameof(EmployeeForm)}.{nameof(input.Email)}", "Email không đúng định dạng.");
        }

        string passwordKey = $"{nameof(EmployeeForm)}.{nameof(input.Password)}";
        if (input.Id is null && string.IsNullOrEmpty(input.Password))
        {
            ModelState.AddModelError(passwordKey, "Nhập mật khẩu.");
        }
        else if (!string.IsNullOrEmpty(input.Password) && input.Password.Length < Employee.MinPasswordLength)
        {
            ModelState.AddModelError(passwordKey, $"Mật khẩu mới phải có ít nhất {Employee.MinPasswordLength} ký tự.");
        }
    }

    /// <summary>Department form fields (InputModel of the GUI, not the Department entity).</summary>
    public sealed class DepartmentInput
    {
        /// <summary>Null when adding; the department being edited otherwise.</summary>
        public int? Id { get; set; }

        /// <summary>Code, e.g. GUEST; read-only when editing (the service keeps the stored one).</summary>
        [Required(ErrorMessage = "Nhập mã phòng ban.")]
        public string? Code { get; set; }

        /// <summary>Display name.</summary>
        [Required(ErrorMessage = "Nhập tên phòng ban.")]
        public string? Name { get; set; }
    }

    /// <summary>Employee form fields (InputModel of the GUI, not the Employee entity).</summary>
    public sealed class EmployeeInput
    {
        /// <summary>Null when adding; the employee being edited otherwise.</summary>
        public int? Id { get; set; }

        /// <summary>Full name.</summary>
        [Required(ErrorMessage = "Nhập họ tên.")]
        public string? FullName { get; set; }

        /// <summary>Login name.</summary>
        [Required(ErrorMessage = "Nhập tên đăng nhập.")]
        public string? Username { get; set; }

        /// <summary>10 digits starting with 0 (checked in the handler, like the Domain).</summary>
        [Required(ErrorMessage = "Nhập số điện thoại.")]
        public string? Phone { get; set; }

        /// <summary>Email address (checked in the handler, like the Domain).</summary>
        [Required(ErrorMessage = "Nhập email.")]
        public string? Email { get; set; }

        /// <summary>Role chosen in the list.</summary>
        [Required(ErrorMessage = "Chọn vai trò.")]
        public EmployeeRole? Role { get; set; }

        /// <summary>Department chosen in the list.</summary>
        [Required(ErrorMessage = "Chọn phòng ban.")]
        public int? DepartmentId { get; set; }

        /// <summary>Required when adding; empty when editing keeps the current password. Never sent back to the page.</summary>
        [DataType(DataType.Password)]
        public string? Password { get; set; }
    }

    /// <summary>Lock / unlock form fields, filled by the row button.</summary>
    public sealed class ActiveInput
    {
        /// <summary>The employee to lock or unlock.</summary>
        [Required(ErrorMessage = "Chọn nhân viên.")]
        public int? EmployeeId { get; set; }

        /// <summary>False to lock, true to unlock.</summary>
        public bool IsActive { get; set; }
    }
}
