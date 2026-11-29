using BuenaOnda.Application.Common;
using BuenaOnda.Application.Purchasing;
using BuenaOnda.Domain.Purchasing;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Purchasing;

internal sealed class SupplierRepository(BuenaOndaDbContext dbContext) : ISupplierRepository
{
    public async Task<Page<Supplier>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Supplier>().AsNoTracking();

        var total = await query.CountAsync(cancellationToken);
        var suppliers = await query
            .OrderBy(supplier => supplier.Name)
            .ThenBy(supplier => supplier.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<Supplier>(suppliers, total);
    }

    public Task<Supplier?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Supplier>().SingleOrDefaultAsync(supplier => supplier.Id == id, cancellationToken);

    public async Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default)
    {
        dbContext.Add(supplier);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
