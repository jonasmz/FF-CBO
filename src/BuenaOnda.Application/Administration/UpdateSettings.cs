using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Actualiza la configuración del restaurante.
/// </summary>
public sealed class UpdateSettings(
    IRestaurantSettingsRepository repository,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<RestaurantSettings>> ExecuteAsync(
        string name,
        string? address,
        string? phone,
        string? email,
        string currencyCode,
        bool requiresReversalApproval,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<RestaurantSettings>(
            async token =>
            {
                var settings = await repository.GetAsync(token);

                if (settings.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return AdministrationErrors.SettingsModified;
                }

                var oldValues = AdministrationAudit.Values(settings);
                var changed = settings.Update(
                    name, address, phone, email, currencyCode, requiresReversalApproval, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (changed.Value)
                {
                    audit.Write(new AuditEntry(
                        AdministrationAudit.SettingsUpdated,
                        AdministrationAudit.SettingsEntity,
                        settings.Id)
                    {
                        OldValues = oldValues,
                        NewValues = AdministrationAudit.Values(settings),
                    });
                }

                // La versión nueva queda asignada en la entidad al guardar.
                return settings;
            },
            cancellationToken);
}
