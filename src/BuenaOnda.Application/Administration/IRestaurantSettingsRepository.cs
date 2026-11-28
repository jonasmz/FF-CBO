using BuenaOnda.Domain.Administration;

namespace BuenaOnda.Application.Administration;

public interface IRestaurantSettingsRepository
{
    /// <summary>La configuración, que se carga al arrancar.</summary>
    Task<RestaurantSettings> GetAsync(CancellationToken cancellationToken = default);
}
