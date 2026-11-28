using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class MenuItemRepository(BuenaOndaDbContext dbContext) : IMenuItemRepository
{
    private const string LikeEscape = "\\";

    public async Task<Page<MenuItemListing>> ListAsync(
        MenuItemFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query =
            from item in dbContext.Set<MenuItem>().AsNoTracking()
            join category in dbContext.Set<Category>() on item.CategoryId equals category.Id
            select new { Item = item, CategoryIsActive = category.IsActive };

        if (filter.CategoryId is { } categoryId)
        {
            query = query.Where(row => row.Item.CategoryId == categoryId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var pattern = Contains(filter.Text.Trim());
            query = query.Where(row =>
                EF.Functions.ILike(row.Item.Name, pattern, LikeEscape)
                || (row.Item.Sku != null && EF.Functions.ILike(row.Item.Sku, pattern, LikeEscape)));
        }

        if (filter.IsOffered is { } isOffered)
        {
            query = query.Where(row => (row.Item.IsAvailable && row.CategoryIsActive) == isOffered);
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(row => row.Item.Name)
            .ThenBy(row => row.Item.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<MenuItemListing>(
            [.. rows.Select(row => new MenuItemListing(row.Item, row.CategoryIsActive))], total);
    }

    public async Task<MenuItemListing?> FindListingAsync(long id, CancellationToken cancellationToken = default)
    {
        var row = await (
            from item in dbContext.Set<MenuItem>().AsNoTracking()
            join category in dbContext.Set<Category>() on item.CategoryId equals category.Id
            where item.Id == id
            select new { Item = item, CategoryIsActive = category.IsActive })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null ? null : new MenuItemListing(row.Item, row.CategoryIsActive);
    }

    public Task<MenuItem?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<MenuItem>().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<bool> IsSkuTakenAsync(
        string sku,
        long? exceptId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Set<MenuItem>().AnyAsync(
            item => item.Sku == sku && item.Id != exceptId,
            cancellationToken);

    public async Task AddAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        dbContext.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // Los comodines del texto buscado se toman como caracteres comunes.
    private static string Contains(string text)
    {
        var literal = text
            .Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);

        return $"%{literal}%";
    }
}
