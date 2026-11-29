using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Recibe completa una orden pedida: ingresa el stock y actualiza los costos, todo o nada.
/// </summary>
public sealed class ReceivePurchaseOrder(
    IPurchaseOrderRepository orders,
    IStockLedger ledger,
    ICurrentUser currentUser,
    IUserAdministration users,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<PurchaseOrderDetails>> ExecuteAsync(
        long id,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<PurchaseOrderDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("La recepción requiere un usuario autenticado.");
                var account = await users.FindAsync(userId, token);
                var order = await orders.FindAsync(id, token);

                if (order is null)
                {
                    return PurchasingErrors.PurchaseOrderNotFound;
                }

                var ingredients = await ledger.LockManyAsync(
                    [.. order.Items.Select(item => item.IngredientId)], token);
                var oldValues = PurchasingAudit.Values(order);
                oldValues["ingredients"] = PurchasingAudit.Balances(ingredients);

                var received = order.Receive(
                    ingredients, userId, account?.EmployeeId, timeProvider.GetUtcNow());

                if (received.IsFailure)
                {
                    return received.Error;
                }

                // Guarda también la orden y los costos. Una recepción simultánea de la misma orden choca con
                // su versión de fila o con el índice único de los movimientos de compra.
                var recorded = await ledger.RecordAsync(received.Value, token);

                if (recorded.IsFailure)
                {
                    return recorded.Error;
                }

                var newValues = PurchasingAudit.Values(order);
                newValues["ingredients"] = PurchasingAudit.Balances(ingredients);
                audit.Write(PurchasingAudit.OnPurchaseOrder(PurchasingAudit.PurchaseOrderReceived, id) with
                {
                    OldValues = oldValues,
                    NewValues = newValues,
                });

                return PurchaseOrderDetails.From(order);
            },
            cancellationToken);
}
