using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Crea una orden de compra en borrador, a nombre del usuario de la solicitud.
/// </summary>
public sealed class CreatePurchaseOrder(
    IPurchaseOrderRepository orders,
    ISupplierRepository suppliers,
    IStockLedger ledger,
    ICurrentUser currentUser,
    IRestaurantCalendar calendar,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    /// <param name="supplierId">Proveedor.</param>
    /// <param name="orderNumber">Número opcional.</param>
    /// <param name="orderDate">Fecha de la orden; sin valor, la de hoy en el restaurante.</param>
    /// <param name="notes">Observaciones.</param>
    /// <param name="items">Líneas; puede estar vacía.</param>
    /// <param name="cancellationToken">Cancelación de la operación.</param>
    public Task<Result<PurchaseOrderDetails>> ExecuteAsync(
        long supplierId,
        string? orderNumber,
        DateOnly? orderDate,
        string? notes,
        IReadOnlyCollection<PurchaseLineData> items,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<PurchaseOrderDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("La orden requiere un usuario autenticado.");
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

                var created = PurchaseOrder.Create(
                    supplier,
                    orderNumber,
                    orderDate ?? calendar.Today,
                    notes,
                    lines.Value,
                    userId,
                    timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created.Error;
                }

                var order = created.Value;

                // El índice único cubre las altas simultáneas; esta consulta da el motivo preciso.
                if (order.OrderNumber is { } number
                    && await orders.IsOrderNumberTakenAsync(number, cancellationToken: token))
                {
                    return PurchasingErrors.OrderNumberTaken;
                }

                await orders.AddAsync(order, token);
                audit.Write(PurchasingAudit.OnPurchaseOrder(PurchasingAudit.PurchaseOrderCreated, order.Id) with
                {
                    NewValues = PurchasingAudit.Values(order),
                });

                return PurchaseOrderDetails.From(order);
            },
            cancellationToken);
}
