using BuenaOnda.Application.Catalog;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class ComboImageStore(BuenaOndaDbContext dbContext) : IComboImageStore
{
    public async Task SaveAsync(long comboId, MenuItemImage image, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Set<ComboImageRecord>().FindAsync([comboId], cancellationToken);

        if (record is null)
        {
            dbContext.Set<ComboImageRecord>().Add(
                new ComboImageRecord { ComboId = comboId, ContentType = image.ContentType, Content = image.Content });
            return;
        }

        record.ContentType = image.ContentType;
        record.Content = image.Content;
    }

    public async Task<MenuItemImage?> FindAsync(long comboId, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Set<ComboImageRecord>().AsNoTracking()
            .SingleOrDefaultAsync(image => image.ComboId == comboId, cancellationToken);

        return record is null ? null : new MenuItemImage(record.ContentType, record.Content);
    }

    public async Task DeleteAsync(long comboId, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Set<ComboImageRecord>().FindAsync([comboId], cancellationToken);

        if (record is not null)
        {
            dbContext.Set<ComboImageRecord>().Remove(record);
        }
    }
}
