using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Administration;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Eventos de auditoría del módulo de administración.
/// </summary>
public static class AdministrationAudit
{
    public const string SettingsEntity = "restaurant_settings";
    public const string EmployeeEntity = "employee";

    public const string SettingsUpdated = "settings.updated";
    public const string EmployeeCreated = "employees.created";
    public const string EmployeeUpdated = "employees.updated";
    public const string EmployeeDeactivated = "employees.deactivated";
    public const string UserEmployeeLinked = "users.employee_linked";
    public const string UserEmployeeUnlinked = "users.employee_unlinked";

    /// <summary>Datos auditables de la configuración.</summary>
    internal static Dictionary<string, object?> Values(RestaurantSettings settings) => new()
    {
        ["name"] = settings.Name,
        ["address"] = settings.Address,
        ["phone"] = settings.Phone,
        ["email"] = settings.Email,
        ["currencyCode"] = settings.CurrencyCode,
        ["requiresReversalApproval"] = settings.RequiresReversalApproval,
    };

    /// <summary>Datos auditables de un empleado.</summary>
    internal static Dictionary<string, object?> Values(Employee employee) => new()
    {
        ["employeeCode"] = employee.EmployeeCode,
        ["firstName"] = employee.FirstName,
        ["lastName"] = employee.LastName,
        ["phone"] = employee.Phone,
        ["isActive"] = employee.IsActive,
    };

    /// <summary>Evento sobre un empleado.</summary>
    internal static AuditEntry OnEmployee(string eventType, long employeeId) =>
        new(eventType, EmployeeEntity, employeeId);
}
