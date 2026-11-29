using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Consulta de órdenes de compra.
/// </summary>
public sealed class PurchaseOrderQueries(IPurchaseOrderRepository orders)
{
    public async Task<Page<PurchaseOrderSummary>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await orders.ListAsync(page, cancellationToken);

        return new Page<PurchaseOrderSummary>(
            [.. found.Items.Select(PurchaseOrderSummary.From)], found.Total);
    }

    public async Task<Result<PurchaseOrderDetails>> GetAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var order = await orders.FindAsync(id, cancellationToken);

        return order is null ? PurchasingErrors.PurchaseOrderNotFound : PurchaseOrderDetails.From(order);
    }
}
