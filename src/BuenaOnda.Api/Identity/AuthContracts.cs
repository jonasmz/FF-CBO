using System.ComponentModel.DataAnnotations;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Api.Identity;

/// <summary>Credenciales de inicio de sesión.</summary>
public sealed record LoginRequest(
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string Email,
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MaxLength(256, ErrorMessage = "La contraseña no puede superar los 256 caracteres.")]
    string Password);

/// <summary>Sesión iniciada. El access token se envía como <c>Authorization: Bearer</c>.</summary>
public sealed record LoginResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt);

/// <summary>Datos de la sesión, según el access token.</summary>
public sealed record SessionResponse(long UserId, string Email, Role Role);
