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

/// <summary>Refresh token de la sesión.</summary>
public sealed record RefreshTokenRequest(
    [Required(ErrorMessage = "El refresh token es obligatorio.")]
    [MaxLength(256, ErrorMessage = "El refresh token no puede superar los 256 caracteres.")]
    string RefreshToken);

/// <summary>
/// Credenciales de la sesión. El access token se envía como <c>Authorization: Bearer</c>; el refresh
/// token sirve una sola vez para renovarla.
/// </summary>
public sealed record SessionTokensResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

/// <summary>Pedido del enlace de recuperación.</summary>
public sealed record ForgotPasswordRequest(
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string Email);

/// <summary>Contraseña nueva, con el correo y el token del enlace de recuperación.</summary>
public sealed record ResetPasswordRequest(
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string Email,
    [Required(ErrorMessage = "El token es obligatorio.")]
    [MaxLength(2048, ErrorMessage = "El token no puede superar los 2048 caracteres.")]
    string Token,
    [Required(ErrorMessage = "La contraseña nueva es obligatoria.")]
    [MaxLength(256, ErrorMessage = "La contraseña no puede superar los 256 caracteres.")]
    string NewPassword);

/// <summary>Cambio de la propia contraseña.</summary>
public sealed record ChangePasswordRequest(
    [Required(ErrorMessage = "La contraseña actual es obligatoria.")]
    [MaxLength(256, ErrorMessage = "La contraseña no puede superar los 256 caracteres.")]
    string CurrentPassword,
    [Required(ErrorMessage = "La contraseña nueva es obligatoria.")]
    [MaxLength(256, ErrorMessage = "La contraseña no puede superar los 256 caracteres.")]
    string NewPassword);

/// <summary>Datos de la sesión, según el access token.</summary>
public sealed record SessionResponse(long UserId, string Email, Role Role);
