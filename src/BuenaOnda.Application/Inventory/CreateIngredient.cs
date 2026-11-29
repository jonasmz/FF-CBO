using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Da de alta un ingrediente, sin stock.
/// </summary>
public sealed class CreateIngredient(
    IIngredientRepository ingredients,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<Ingredient>> ExecuteAsync(
        string name,
        string baseUnit,
        decimal unitPrice,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<Ingredient>(
            async token =>
            {
                var created = Ingredient.Create(name, baseUnit, unitPrice, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created;
                }

                var ingredient = created.Value;

                // El índice único cubre las altas simultáneas; esta consulta da el motivo preciso.
                if (await ingredients.IsNameTakenAsync(ingredient.Name, cancellationToken: token))
                {
                    return InventoryErrors.IngredientNameTaken;
                }

                await ingredients.AddAsync(ingredient, token);
                audit.Write(InventoryAudit.OnIngredient(InventoryAudit.IngredientCreated, ingredient.Id) with
                {
                    NewValues = InventoryAudit.Values(ingredient),
                });

                return ingredient;
            },
            cancellationToken);
}
