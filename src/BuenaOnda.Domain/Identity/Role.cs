namespace BuenaOnda.Domain.Identity;

/// <summary>
/// Rol de acceso. Cada usuario tiene exactamente uno.
/// </summary>
public enum Role
{
    Admin,
    Cashier,
}

public static class RoleCodes
{
    /// <summary>Nombre estable del rol, tal como se guarda y se publica (<c>ADMIN</c>).</summary>
    public static string ToCode(this Role role) => role switch
    {
        Role.Admin => "ADMIN",
        Role.Cashier => "CASHIER",
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Rol desconocido."),
    };

    /// <summary>Rol con ese nombre, o <c>null</c> si no existe.</summary>
    public static Role? FromCode(string? code) => code switch
    {
        "ADMIN" => Role.Admin,
        "CASHIER" => Role.Cashier,
        _ => null,
    };
}
