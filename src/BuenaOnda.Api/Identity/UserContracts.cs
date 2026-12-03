using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Api.Identity;

/// <summary>
/// Alta de un usuario. Con <c>password</c> la cuenta queda lista para usarse; sin ella, la define el usuario con
/// el enlace que recibe por correo. Con <c>employee</c> se crea y vincula también su empleado.
/// </summary>
public sealed record CreateUserRequest(
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string Email,
    [Required(ErrorMessage = "El rol es obligatorio.")]
    Role? Role,
    [MaxLength(128, ErrorMessage = "La contraseña no puede superar los 128 caracteres.")]
    string? Password,
    CreateUserEmployee? Employee);

/// <summary>Empleado que se da de alta junto con el usuario y queda vinculado a él.</summary>
public sealed record CreateUserEmployee(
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

/// <summary>Edición de un usuario, con la versión que se leyó. Un <c>password</c> informado reemplaza al actual.</summary>
public sealed record UpdateUserRequest(
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string Email,
    [Required(ErrorMessage = "El rol es obligatorio.")]
    Role? Role,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version,
    [MaxLength(128, ErrorMessage = "La contraseña no puede superar los 128 caracteres.")]
    string? Password);

/// <summary>
/// Empleado del usuario. El campo es obligatorio, para no desvincular por omisión: <c>null</c> desvincula.
/// </summary>
public sealed record LinkEmployeeRequest([property: JsonRequired] long? EmployeeId);

/// <summary>
/// Usuario. <c>hasPassword</c> es falso mientras no defina su contraseña; <c>version</c> se envía al
/// editarlo.
/// </summary>
public sealed record UserResponse(
    long Id,
    string Email,
    Role Role,
    bool IsActive,
    bool HasPassword,
    long? EmployeeId,
    DateTimeOffset? LastLoginAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static UserResponse From(UserAccount user) => new(
        user.Id.Value,
        user.Email,
        user.Role,
        user.IsActive,
        user.HasPassword,
        user.EmployeeId,
        user.LastLoginAt,
        user.CreatedAt,
        user.UpdatedAt,
        user.Version);
}
