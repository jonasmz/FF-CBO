using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class ComboRepository(BuenaOndaDbContext dbContext) : IComboRepository
{
    public async Task<Page<ComboListing>> ListAsync(
        bool offeredOnly,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Combo>().AsNoTracking();

        if (offeredOnly)
        {
            // Activo y sin productos que no se ofrezcan (RN-10-05).
            query = query.Where(combo =>
                combo.IsActive
                && !(
                    from item in dbContext.Set<ComboItem>()
                    join menuItem in dbContext.Set<MenuItem>() on item.MenuItemId equals menuItem.Id
                    join category in dbContext.Set<Category>() on menuItem.CategoryId equals category.Id
                    where item.ComboId == combo.Id && !(menuItem.IsAvailable && category.IsActive)
                    select item).Any());
        }

        var total = await query.CountAsync(cancellationToken);
        var combos = await query
            .Include(combo => combo.Items)
            .OrderBy(combo => combo.Name)
            .ThenBy(combo => combo.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<ComboListing>(await ListingsAsync(combos, cancellationToken), total);
    }

    public async Task<ComboListing?> FindListingAsync(long id, CancellationToken cancellationToken = default)
    {
        var combo = await dbContext.Set<Combo>()
            .AsNoTracking()
            .Include(combo => combo.Items)
            .SingleOrDefaultAsync(combo => combo.Id == id, cancellationToken);

        return combo is null ? null : (await ListingsAsync([combo], cancellationToken))[0];
    }

    public Task<Combo?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Combo>()
            .Include(combo => combo.Items)
            .SingleOrDefaultAsync(combo => combo.Id == id, cancellationToken);

    public async Task AddAsync(Combo combo, CancellationToken cancellationToken = default)
    {
        dbContext.Add(combo);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // El combo ya está seguido por el contexto: basta con guardar.
    public Task SaveAsync(Combo combo, CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    // Datos actuales de los productos de los combos, en una sola consulta.
    private async Task<IReadOnlyList<ComboListing>> ListingsAsync(
        IReadOnlyList<Combo> combos,
        CancellationToken cancellationToken)
    {
        var ids = combos.SelectMany(combo => combo.Items).Select(item => item.MenuItemId).Distinct().ToList();
        var products = await (
            from menuItem in dbContext.Set<MenuItem>().AsNoTracking()
            join category in dbContext.Set<Category>() on menuItem.CategoryId equals category.Id
            where ids.Contains(menuItem.Id)
            select new { menuItem.Id, menuItem.Name, menuItem.Price, menuItem.IsAvailable, menuItem.ImageUpdatedAt, category.IsActive })
            .ToDictionaryAsync(
                row => row.Id,
                row => new ComboProductListing(row.Id, row.Name, row.Price, row.IsAvailable && row.IsActive, row.ImageUpdatedAt),
                cancellationToken);

        return
        [
            .. combos.Select(combo => new ComboListing(
                combo, [.. combo.Items.Select(item => products[item.MenuItemId])])),
        ];
    }
}
