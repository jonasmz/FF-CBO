using Microsoft.AspNetCore.Identity;

namespace BuenaOnda.Infrastructure.Identity;

/// <summary>
/// Usuario de ASP.NET Core Identity. El dominio solo conoce su identificador.
/// </summary>
public sealed class AppUser : IdentityUser<long>
{
    /// <summary>Empleado vinculado: como máximo uno, y cada empleado con un solo usuario (RN-03-05).</summary>
    public long? EmployeeId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset? LastLoginAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
