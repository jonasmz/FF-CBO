using BuenaOnda.Domain.Administration;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Consulta de la configuración del restaurante.
/// </summary>
public sealed class SettingsQueries(IRestaurantSettingsRepository settings)
{
    public Task<RestaurantSettings> GetAsync(CancellationToken cancellationToken = default) =>
        settings.GetAsync(cancellationToken);
}
