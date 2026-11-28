using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Registra mermas y ajustes a nombre del usuario de la solicitud.
/// </summary>
public sealed class ManualStockMovements(
    IStockLedger ledger,
    ICurrentUser currentUser,
    IUserAdministration users,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    private delegate Result<StockMovement> MovementFactory(
        Ingredient ingredient,
        UserId userId,
        long? employeeId,
        DateTimeOffset now);

    /// <param name="ingredientId">Ingrediente afectado.</param>
    /// <param name="quantity">Cantidad perdida, mayor que 0.</param>
    /// <param name="reason">Motivo de la merma.</param>
    /// <param name="cancellationToken">Cancelación de la operación.</param>
    public Task<Result<StockMovement>> RecordWasteAsync(
        long ingredientId,
        decimal quantity,
        string reason,
        CancellationToken cancellationToken = default) =>
        RecordAsync(
            ingredientId,
            InventoryAudit.WasteRecorded,
            (ingredient, userId, employeeId, now) =>
                StockMovement.Waste(ingredient, quantity, reason, userId, employeeId, now),
            cancellationToken);

    /// <param name="ingredientId">Ingrediente afectado.</param>
    /// <param name="quantityDelta">Cantidad que suma, o resta si es negativa.</param>
    /// <param name="reason">Motivo del ajuste.</param>
    /// <param name="cancellationToken">Cancelación de la operación.</param>
    public Task<Result<StockMovement>> RecordAdjustmentAsync(
        long ingredientId,
        decimal quantityDelta,
        string reason,
        CancellationToken cancellationToken = default) =>
        RecordAsync(
            ingredientId,
            InventoryAudit.AdjustmentRecorded,
            (ingredient, userId, employeeId, now) =>
                StockMovement.Adjustment(ingredient, quantityDelta, reason, userId, employeeId, now),
            cancellationToken);

    private Task<Result<StockMovement>> RecordAsync(
        long ingredientId,
        string eventType,
        MovementFactory create,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteAsync<StockMovement>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("El movimiento requiere un usuario autenticado.");
                var account = await users.FindAsync(userId, token);

                // Bloqueado: no puede desactivarse ni cambiar de saldo mientras se registra.
                var ingredient = await ledger.LockAsync(ingredientId, token);

                if (ingredient is null)
                {
                    return InventoryErrors.IngredientNotFound;
                }

                var created = create(ingredient, userId, account?.EmployeeId, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created;
                }

                var movement = created.Value;
                var previousStock = ingredient.StockQuantity;
                var recorded = await ledger.RecordAsync([movement], token);

                if (recorded.IsFailure)
                {
                    return recorded.Error;
                }

                audit.Write(InventoryAudit.OnIngredient(eventType, ingredientId) with
                {
                    OldValues = new Dictionary<string, object?> { ["stockQuantity"] = previousStock.Value },
                    NewValues = InventoryAudit.Values(movement, ingredient.StockQuantity),
                });

                return movement;
            },
            cancellationToken);
}
