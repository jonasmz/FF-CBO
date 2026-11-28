using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Administration;

namespace BuenaOnda.Api.Administration;

/// <summary>Alta de un empleado.</summary>
public sealed record CreateEmployeeRequest(
    [MaxLength(30, ErrorMessage = "El código no puede superar los 30 caracteres.")]
    string? EmployeeCode,
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    string FirstName,
    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El apellido no puede superar los 100 caracteres.")]
    string LastName,
    [MaxLength(30, ErrorMessage = "El teléfono no puede superar los 30 caracteres.")]
    string? Phone);

/// <summary>Reemplaza los datos de un empleado, con la versión que se leyó.</summary>
public sealed record UpdateEmployeeRequest(
    [MaxLength(30, ErrorMessage = "El código no puede superar los 30 caracteres.")]
    string? EmployeeCode,
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    string FirstName,
    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El apellido no puede superar los 100 caracteres.")]
    string LastName,
    [MaxLength(30, ErrorMessage = "El teléfono no puede superar los 30 caracteres.")]
    string? Phone,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>
/// Empleado; <c>version</c> se envía al editarlo. <c>phone</c> solo lo ve ADMIN.
/// </summary>
public sealed record EmployeeResponse(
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
    internal static EmployeeResponse From(EmployeeDetails employee) => new(
        employee.Id,
        employee.EmployeeCode,
        employee.FirstName,
        employee.LastName,
        employee.Phone,
        employee.IsActive,
        employee.CreatedAt,
        employee.UpdatedAt,
        employee.Version);
}
