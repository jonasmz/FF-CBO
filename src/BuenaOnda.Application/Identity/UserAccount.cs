using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Cuenta de usuario, tal como la administra un ADMIN.
/// </summary>
/// <param name="HasPassword">Falso mientras el usuario no la defina con el enlace que recibe.</param>
/// <param name="Version">Cambia con cada modificación de la cuenta; evita pisar cambios ajenos.</param>
public sealed record UserAccount(
    UserId Id,
    string Email,
    Role Role,
    bool IsActive,
    bool HasPassword,
    DateTimeOffset? LastLoginAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    public bool IsActiveAdmin => IsActive && Role == Role.Admin;
}
