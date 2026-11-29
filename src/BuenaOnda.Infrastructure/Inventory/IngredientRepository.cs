using BuenaOnda.Application.Common;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Inventory;

internal sealed class IngredientRepository(BuenaOndaDbContext dbContext) : IIngredientRepository
{
    public async Task<Page<Ingredient>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Ingredient>().AsNoTracking();

        var total = await query.CountAsync(cancellationToken);
        var ingredients = await query
            .OrderBy(ingredient => ingredient.Name)
            .ThenBy(ingredient => ingredient.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<Ingredient>(ingredients, total);
    }

    public Task<Ingredient?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Ingredient>().SingleOrDefaultAsync(ingredient => ingredient.Id == id, cancellationToken);

    // Ambos lados se pasan a minúsculas en la base, como el índice único.
    public Task<bool> IsNameTakenAsync(
        string name,
        long? exceptId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Database
            .SqlQuery<bool>(
                $"""
                SELECT EXISTS (
                    SELECT 1 FROM ingredients
                    WHERE LOWER(name) = LOWER({name}) AND id IS DISTINCT FROM {exceptId}
                ) AS "Value"
                """)
            .SingleAsync(cancellationToken);

    public async Task AddAsync(Ingredient ingredient, CancellationToken cancellationToken = default)
    {
        dbContext.Add(ingredient);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
