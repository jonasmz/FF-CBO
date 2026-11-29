using BuenaOnda.Application.Common;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Sales;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Inventory;

internal sealed class StockLedger(BuenaOndaDbContext dbContext) : IStockLedger
{
    public async Task<Ingredient?> LockAsync(long ingredientId, CancellationToken cancellationToken = default) =>
        (await LockAllAsync([ingredientId], cancellationToken)).SingleOrDefault();

    public async Task<IReadOnlyList<Ingredient>> LockManyAsync(
        IReadOnlyCollection<long> ingredientIds,
        CancellationToken cancellationToken = default) =>
        await LockAllAsync([.. ingredientIds.Distinct()], cancellationToken);

    public async Task<Result> RecordAsync(
        IReadOnlyCollection<StockMovement> movements,
        CancellationToken cancellationToken = default)
    {
        long[] ids = [.. movements.Select(movement => movement.IngredientId).Distinct()];
        var ingredients = (await LockAllAsync(ids, cancellationToken))
            .ToDictionary(ingredient => ingredient.Id);

        foreach (var movement in movements)
        {
            if (!ingredients.TryGetValue(movement.IngredientId, out var ingredient))
            {
                return InventoryErrors.IngredientNotFound;
            }

            var applied = ingredient.Apply(movement);

            if (applied.IsFailure)
            {
                return applied.Error;
            }

            dbContext.Add(movement);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<StockMovement>> ListForSaleItemAsync(
        long saleItemId,
        CancellationToken cancellationToken = default)
    {
        var adjustments = dbContext.Set<SaleAdjustment>()
            .Where(adjustment => adjustment.SaleItemId == saleItemId);

        var refundItems = dbContext.Set<RefundItem>()
            .Where(item => item.SaleItemId == saleItemId);

        return await dbContext.Set<StockMovement>()
            .AsNoTracking()
            .Where(movement => movement.SaleItemId == saleItemId
                || adjustments.Any(adjustment => adjustment.Id == movement.SaleAdjustmentId)
                || refundItems.Any(item => item.Id == movement.SaleRefundItemId))
            .ToListAsync(cancellationToken);
    }

    public async Task<Page<StockMovement>> ListAsync(
        long ingredientId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<StockMovement>()
            .AsNoTracking()
            .Where(movement => movement.IngredientId == ingredientId);

        var total = await query.CountAsync(cancellationToken);
        var movements = await query
            .OrderByDescending(movement => movement.OccurredAt)
            .ThenByDescending(movement => movement.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<StockMovement>(movements, total);
    }

    public Task<bool> HasMovementsAsync(long ingredientId, CancellationToken cancellationToken = default) =>
        dbContext.Set<StockMovement>().AnyAsync(
            movement => movement.IngredientId == ingredientId,
            cancellationToken);

    private async Task<List<Ingredient>> LockAllAsync(long[] ids, CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("El stock solo se mueve dentro de una transacción.");
        }

        // Todas las operaciones bloquean en el mismo orden, para que no se interbloqueen. El bloqueo va
        // aparte: SELECT * no trae la columna xmin que usa la versión.
        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM ingredients WHERE id = ANY({ids}) ORDER BY id FOR NO KEY UPDATE",
            cancellationToken);

        // Lo leído antes del bloqueo puede estar desactualizado. Lo que tenga cambios sin guardar se
        // conserva: la versión de fila lo protege.
        var stale = dbContext.ChangeTracker.Entries<Ingredient>()
            .Where(entry => entry.State == EntityState.Unchanged && ids.Contains(entry.Entity.Id))
            .ToList();

        foreach (var entry in stale)
        {
            await entry.ReloadAsync(cancellationToken);
        }

        return await dbContext.Set<Ingredient>()
            .Where(ingredient => ids.Contains(ingredient.Id))
            .ToListAsync(cancellationToken);
    }
}
