using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Sales;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class DiscountRepository(BuenaOndaDbContext dbContext) : IDiscountRepository
{
    public async Task<Page<Discount>> ListAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Discount>().AsNoTracking();

        var total = await query.CountAsync(cancellationToken);
        var discounts = await query
            .OrderBy(discount => discount.Name)
            .ThenBy(discount => discount.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<Discount>(discounts, total);
    }

    public Task<Discount?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Discount>().SingleOrDefaultAsync(discount => discount.Id == id, cancellationToken);

    public async Task AddAsync(Discount discount, CancellationToken cancellationToken = default)
    {
        dbContext.Add(discount);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // El descuento ya está seguido por el contexto: basta con guardar.
    public Task SaveAsync(Discount discount, CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
