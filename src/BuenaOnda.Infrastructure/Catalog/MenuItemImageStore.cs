using BuenaOnda.Application.Catalog;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class MenuItemImageStore(BuenaOndaDbContext dbContext) : IMenuItemImageStore
{
    public async Task SaveAsync(long menuItemId, MenuItemImage image, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Set<MenuItemImageRecord>().FindAsync([menuItemId], cancellationToken);

        if (record is null)
        {
            dbContext.Set<MenuItemImageRecord>().Add(
                new MenuItemImageRecord { MenuItemId = menuItemId, ContentType = image.ContentType, Content = image.Content });
            return;
        }

        record.ContentType = image.ContentType;
        record.Content = image.Content;
    }

    public async Task<MenuItemImage?> FindAsync(long menuItemId, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Set<MenuItemImageRecord>().AsNoTracking()
            .SingleOrDefaultAsync(image => image.MenuItemId == menuItemId, cancellationToken);

        return record is null ? null : new MenuItemImage(record.ContentType, record.Content);
    }

    public async Task DeleteAsync(long menuItemId, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Set<MenuItemImageRecord>().FindAsync([menuItemId], cancellationToken);

        if (record is not null)
        {
            dbContext.Set<MenuItemImageRecord>().Remove(record);
        }
    }
}
