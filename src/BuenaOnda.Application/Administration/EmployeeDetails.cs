using System.Globalization;
using BuenaOnda.Domain.Administration;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Datos de un empleado que puede ver quien los pide.
/// </summary>
public sealed record EmployeeDetails(
    long Id,
    string? EmployeeCode,
    string FirstName,
    string LastName,
    string? Phone,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    /// <param name="employee">Empleado ya guardado.</param>
    /// <param name="includeContact">Si se incluyen los datos de contacto.</param>
    public static EmployeeDetails From(Employee employee, bool includeContact) => new(
        employee.Id,
        employee.EmployeeCode,
        employee.FirstName,
        employee.LastName,
        includeContact ? employee.Phone : null,
        employee.IsActive,
        employee.CreatedAt,
        employee.UpdatedAt,
        employee.Version.ToString(CultureInfo.InvariantCulture));
}
