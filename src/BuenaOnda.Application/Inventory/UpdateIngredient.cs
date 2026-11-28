using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Cambia los datos y el estado de un ingrediente. El saldo no se toca.
/// </summary>
public sealed class UpdateIngredient(
    IIngredientRepository ingredients,
    IStockLedger ledger,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<Ingredient>> ExecuteAsync(
        long id,
        string name,
        string baseUnit,
        decimal unitPrice,
        bool isActive,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<Ingredient>(
            async token =>
            {
                var ingredient = await ingredients.FindAsync(id, token);

                if (ingredient is null)
                {
                    return InventoryErrors.IngredientNotFound;
                }

                if (ingredient.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return InventoryErrors.IngredientModified;
                }

                var oldValues = InventoryAudit.Values(ingredient);
                // Un movimiento simultáneo cambia la versión de la fila: esta edición se rechazaría.
                var hasMovements = await ledger.HasMovementsAsync(id, token);
                var changed = ingredient.Update(
                    name, baseUnit, unitPrice, isActive, hasMovements, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return ingredient;
                }

                if (await ingredients.IsNameTakenAsync(ingredient.Name, id, token))
                {
                    return InventoryErrors.IngredientNameTaken;
                }

                audit.Write(InventoryAudit.OnIngredient(InventoryAudit.IngredientUpdated, id) with
                {
                    OldValues = oldValues,
                    NewValues = InventoryAudit.Values(ingredient),
                });

                // La versión nueva queda asignada en la entidad al guardar.
                return ingredient;
            },
            cancellationToken);
}
