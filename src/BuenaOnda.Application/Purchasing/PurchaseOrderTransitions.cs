using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Pide o anula una orden de compra.
/// </summary>
public sealed class PurchaseOrderTransitions(
    IPurchaseOrderRepository orders,
    ISupplierRepository suppliers,
    IStockLedger ledger,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<PurchaseOrderDetails>> OrderAsync(
        long id,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            id,
            PurchasingAudit.PurchaseOrderOrdered,
            async (order, token) =>
            {
                var supplier = await suppliers.FindAsync(order.SupplierId, token)
                    ?? throw new InvalidOperationException("La orden quedó sin proveedor.");
                var ingredients = await ledger.LockManyAsync(
                    [.. order.Items.Select(item => item.IngredientId)], token);

                return order.Order(supplier, ingredients, timeProvider.GetUtcNow());
            },
            cancellationToken);

    public Task<Result<PurchaseOrderDetails>> CancelAsync(
        long id,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(
            id,
            PurchasingAudit.PurchaseOrderCancelled,
            (order, _) => Task.FromResult(order.Cancel(timeProvider.GetUtcNow())),
            cancellationToken);

    private Task<Result<PurchaseOrderDetails>> ExecuteAsync(
        long id,
        string eventType,
        Func<PurchaseOrder, CancellationToken, Task<Result>> apply,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteAsync<PurchaseOrderDetails>(
            async token =>
            {
                var order = await orders.FindAsync(id, token);

                if (order is null)
                {
                    return PurchasingErrors.PurchaseOrderNotFound;
                }

                var oldValues = PurchasingAudit.Values(order);
                var applied = await apply(order, token);

                if (applied.IsFailure)
                {
                    return applied.Error;
                }

                // La versión de fila rechaza el guardado si otra operación cambió la orden entretanto.
                await orders.SaveAsync(order, token);
                audit.Write(PurchasingAudit.OnPurchaseOrder(eventType, id) with
                {
                    OldValues = oldValues,
                    NewValues = PurchasingAudit.Values(order),
                });

                return PurchaseOrderDetails.From(order);
            },
            cancellationToken);
}
