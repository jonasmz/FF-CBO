using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class CategoryRepository(BuenaOndaDbContext dbContext) : ICategoryRepository
{
    public async Task<Page<Category>> ListAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Category>().AsNoTracking();

        var total = await query.CountAsync(cancellationToken);
        var categories = await query
            .OrderBy(category => category.Name)
            .ThenBy(category => category.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<Category>(categories, total);
    }

    public Task<Category?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Category>().SingleOrDefaultAsync(category => category.Id == id, cancellationToken);

    // Ambos lados se pasan a minúsculas en la base, como el índice único.
    public Task<bool> IsNameTakenAsync(
        string name,
        long? exceptId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Database
            .SqlQuery<bool>(
                $"""
                SELECT EXISTS (
                    SELECT 1 FROM categories
                    WHERE LOWER(name) = LOWER({name}) AND id IS DISTINCT FROM {exceptId}
                ) AS "Value"
                """)
            .SingleAsync(cancellationToken);

    public async Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        dbContext.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
