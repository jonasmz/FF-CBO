using BuenaOnda.Application.Common;
using BuenaOnda.Application.Purchasing;
using BuenaOnda.Domain.Purchasing;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Purchasing;

internal sealed class PurchaseOrderRepository(BuenaOndaDbContext dbContext) : IPurchaseOrderRepository
{
    public async Task<Page<PurchaseOrder>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<PurchaseOrder>().AsNoTracking();

        var total = await query.CountAsync(cancellationToken);
        var orders = await query
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<PurchaseOrder>(orders, total);
    }

    public Task<PurchaseOrder?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<PurchaseOrder>()
            .Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<bool> IsOrderNumberTakenAsync(
        string orderNumber,
        long? exceptId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Set<PurchaseOrder>().AnyAsync(
            order => order.OrderNumber == orderNumber && (exceptId == null || order.Id != exceptId),
            cancellationToken);

    public Task<bool> IsIngredientPendingAsync(
        long ingredientId,
        CancellationToken cancellationToken = default) =>
        dbContext.Set<PurchaseOrder>().AnyAsync(
            order => (order.Status == PurchaseOrderStatus.Draft || order.Status == PurchaseOrderStatus.Ordered)
                && order.Items.Any(item => item.IngredientId == ingredientId),
            cancellationToken);

    public async Task AddAsync(PurchaseOrder order, CancellationToken cancellationToken = default)
    {
        dbContext.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // La orden ya está seguida por el contexto: basta con guardar.
    public Task SaveAsync(PurchaseOrder order, CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
