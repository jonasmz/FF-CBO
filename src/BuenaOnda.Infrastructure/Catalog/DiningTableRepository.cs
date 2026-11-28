using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class DiningTableRepository(BuenaOndaDbContext dbContext) : IDiningTableRepository
{
    public async Task<Page<DiningTable>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<DiningTable>().AsNoTracking();

        var total = await query.CountAsync(cancellationToken);
        var tables = await query
            .OrderBy(table => table.TableNumber)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<DiningTable>(tables, total);
    }

    public Task<DiningTable?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<DiningTable>().SingleOrDefaultAsync(table => table.Id == id, cancellationToken);

    public Task<bool> IsNumberTakenAsync(
        int tableNumber,
        long? exceptId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Set<DiningTable>().AnyAsync(
            table => table.TableNumber == tableNumber && table.Id != exceptId,
            cancellationToken);

    public async Task AddAsync(DiningTable table, CancellationToken cancellationToken = default)
    {
        dbContext.Add(table);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
