using System.Globalization;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Reemplaza la cabecera y las líneas de un borrador.
/// </summary>
public sealed class UpdatePurchaseOrder(
    IPurchaseOrderRepository orders,
    ISupplierRepository suppliers,
    IStockLedger ledger,
    TimeProvider timeProvider,
    IUnitOfWork unitOfWork)
{
    public Task<Result<PurchaseOrderDetails>> ExecuteAsync(
        long id,
        long supplierId,
        string? orderNumber,
        DateOnly orderDate,
        string? notes,
        IReadOnlyCollection<PurchaseLineData> items,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<PurchaseOrderDetails>(
            async token =>
            {
                var order = await orders.FindAsync(id, token);

                if (order is null)
                {
                    return PurchasingErrors.PurchaseOrderNotFound;
                }

                if (order.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return PurchasingErrors.PurchaseOrderModified;
                }

                // Antes que los datos nuevos: una orden que ya no es borrador no admite ninguno.
                if (order.Status != PurchaseOrderStatus.Draft)
                {
                    return PurchasingErrors.PurchaseOrderNotDraft;
                }

                var supplier = await suppliers.FindAsync(supplierId, token);

                if (supplier is null)
                {
                    return PurchasingErrors.SupplierNotFound;
                }

                var lines = await PurchaseLines.LoadAsync(ledger, items, token);

                if (lines.IsFailure)
                {
                    return lines.Error;
                }

                var changed = order.Update(
                    supplier, orderNumber, orderDate, notes, lines.Value, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return PurchaseOrderDetails.From(order);
                }

                if (order.OrderNumber is { } number
                    && await orders.IsOrderNumberTakenAsync(number, id, token))
                {
                    return PurchasingErrors.OrderNumberTaken;
                }

                await orders.SaveAsync(order, token);

                return PurchaseOrderDetails.From(order);
            },
            cancellationToken);
}
