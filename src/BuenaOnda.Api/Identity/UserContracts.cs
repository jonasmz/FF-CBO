using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Api.Identity;

/// <summary>Alta de un usuario. La contraseña la define él con el enlace que recibe.</summary>
public sealed record CreateUserRequest(
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string Email,
    [Required(ErrorMessage = "El rol es obligatorio.")]
    Role? Role);

/// <summary>Edición de un usuario, con la versión que se leyó.</summary>
public sealed record UpdateUserRequest(
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string Email,
    [Required(ErrorMessage = "El rol es obligatorio.")]
    Role? Role,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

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
