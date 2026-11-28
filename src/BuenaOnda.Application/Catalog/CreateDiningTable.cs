using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Da de alta una mesa.
/// </summary>
public sealed class CreateDiningTable(
    IDiningTableRepository tables,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<DiningTable>> ExecuteAsync(
        int tableNumber,
        string? name,
        int capacity,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<DiningTable>(
            async token =>
            {
                var created = DiningTable.Create(tableNumber, name, capacity, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created;
                }

                var table = created.Value;

                // La restricción única cubre las altas simultáneas; esta consulta da el motivo preciso.
                if (await tables.IsNumberTakenAsync(table.TableNumber, cancellationToken: token))
                {
                    return CatalogErrors.TableNumberTaken;
                }

                await tables.AddAsync(table, token);
                audit.Write(CatalogAudit.OnTable(CatalogAudit.TableCreated, table.Id) with
                {
                    NewValues = CatalogAudit.Values(table),
                });

                return table;
            },
            cancellationToken);
}
