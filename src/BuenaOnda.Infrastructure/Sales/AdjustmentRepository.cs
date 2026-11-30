using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Sales;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class AdjustmentRepository(BuenaOndaDbContext dbContext) : IAdjustmentRepository
{
    public async Task<Page<SaleAdjustment>> ListAsync(
        AdjustmentStatus? status,
        long? saleId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<SaleAdjustment>().AsNoTracking();

        if (status is { } requested)
        {
            query = query.Where(adjustment => adjustment.Status == requested);
        }

        if (saleId is { } sale)
        {
            query = query.Where(adjustment => adjustment.SaleId == sale);
        }

        var total = await query.CountAsync(cancellationToken);
        var adjustments = await query
            .OrderByDescending(adjustment => adjustment.CreatedAt)
            .ThenByDescending(adjustment => adjustment.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<SaleAdjustment>(adjustments, total);
    }

    public Task<long?> FindSaleIdAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<SaleAdjustment>()
            .Where(adjustment => adjustment.Id == id)
            .Select(adjustment => (long?)adjustment.SaleId)
            .SingleOrDefaultAsync(cancellationToken);
}
