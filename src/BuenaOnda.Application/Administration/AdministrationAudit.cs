using BuenaOnda.Domain.Administration;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Eventos de auditoría del módulo de administración.
/// </summary>
public static class AdministrationAudit
{
    public const string SettingsEntity = "restaurant_settings";

    public const string SettingsUpdated = "settings.updated";

    /// <summary>Datos auditables de la configuración.</summary>
    internal static Dictionary<string, object?> Values(RestaurantSettings settings) => new()
    {
        ["name"] = settings.Name,
        ["address"] = settings.Address,
        ["phone"] = settings.Phone,
        ["email"] = settings.Email,
        ["currencyCode"] = settings.CurrencyCode,
    };
}
