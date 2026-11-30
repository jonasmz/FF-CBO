using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Sales;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class RefundRepository(BuenaOndaDbContext dbContext) : IRefundRepository
{
    public async Task<Page<Refund>> ListAsync(
        RefundStatus? status,
        long? saleId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Refund>().AsNoTracking();

        if (status is { } requested)
        {
            query = query.Where(refund => refund.Status == requested);
        }

        if (saleId is { } sale)
        {
            query = query.Where(refund => refund.SaleId == sale);
        }

        var total = await query.CountAsync(cancellationToken);
        var refunds = await query
            .OrderByDescending(refund => refund.CreatedAt)
            .ThenByDescending(refund => refund.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Include(refund => refund.Items)
            .Include(refund => refund.Payments)
            // Una sola consulta, para que el estado y las devoluciones sean del mismo momento.
            .AsSingleQuery()
            .ToListAsync(cancellationToken);

        return new Page<Refund>(refunds, total);
    }

    public Task<Refund?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Refund>()
            .AsNoTracking()
            .Include(refund => refund.Items)
            .Include(refund => refund.Payments)
            .AsSingleQuery()
            .SingleOrDefaultAsync(refund => refund.Id == id, cancellationToken);

    public Task<long?> FindSaleIdAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Refund>()
            .Where(refund => refund.Id == id)
            .Select(refund => (long?)refund.SaleId)
            .SingleOrDefaultAsync(cancellationToken);
}
