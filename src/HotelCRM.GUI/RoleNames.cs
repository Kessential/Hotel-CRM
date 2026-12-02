using HotelCRM.Domain.Staff;

namespace HotelCRM.GUI;

/// <summary>
/// Vietnamese names of the roles shown on screen (04-quy-tac.md 1.1): frm001 now, the top bar later.
/// Display text only: permissions never depend on this, they come from the Employee subclass.
/// </summary>
public static class RoleNames
{
    /// <summary>The name of the role as shown on the pages, e.g. "Quản lý".</summary>
    public static string Of(EmployeeRole role)
    {
        return role switch
        {
            EmployeeRole.Administrator => "Quản trị hệ thống",
            EmployeeRole.Manager => "Quản lý",
            EmployeeRole.Receptionist => "Lễ tân",
            EmployeeRole.Agent => "Nhân viên CSKH",
            // Only reachable with a value outside the enum; the CHECK on employees.Role never lets one through.
            _ => role.ToString(),
        };
    }
}
