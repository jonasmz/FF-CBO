using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Cambia los datos y el estado de una mesa.
/// </summary>
public sealed class UpdateDiningTable(
    IDiningTableRepository tables,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<DiningTable>> ExecuteAsync(
        long id,
        int tableNumber,
        string? name,
        int capacity,
        bool isActive,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<DiningTable>(
            async token =>
            {
                var table = await tables.FindAsync(id, token);

                if (table is null)
                {
                    return CatalogErrors.TableNotFound;
                }

                if (table.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return CatalogErrors.TableModified;
                }

                var wasActive = table.IsActive;
                var oldValues = CatalogAudit.Values(table);
                var changed = table.Update(tableNumber, name, capacity, isActive, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return table;
                }

                if (await tables.IsNumberTakenAsync(table.TableNumber, id, token))
                {
                    return CatalogErrors.TableNumberTaken;
                }

                // La baja lógica tiene evento propio; la reactivación se registra como una edición.
                var eventType = wasActive && !table.IsActive
                    ? CatalogAudit.TableDeactivated
                    : CatalogAudit.TableUpdated;
                audit.Write(CatalogAudit.OnTable(eventType, id) with
                {
                    OldValues = oldValues,
                    NewValues = CatalogAudit.Values(table),
                });

                // La versión nueva queda asignada en la entidad al guardar.
                return table;
            },
            cancellationToken);
}
