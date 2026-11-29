using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Agrega, cambia y quita líneas. Cada operación bloquea la venta, así que las simultáneas se ordenan.
/// </summary>
public sealed class SaleItemOperations(
    ISaleRepository sales,
    IMenuItemRepository menuItems,
    ICategoryRepository categories,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SaleDetails>> AddAsync(
        long saleId,
        long menuItemId,
        decimal quantity,
        string? notes,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var product = await menuItems.FindAsync(menuItemId, token);

                if (product is null)
                {
                    return CatalogErrors.MenuItemNotFound;
                }

                var category = await categories.FindAsync(product.CategoryId, token)
                    ?? throw new InvalidOperationException("El producto no tiene categoría.");
                var added = sale.AddItem(product, category, quantity, notes, timeProvider.GetUtcNow());

                if (added.IsFailure)
                {
                    return added.Error;
                }

                await sales.SaveAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.ItemAdded, saleId) with
                {
                    NewValues = SaleAudit.Values(added.Value, sale),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);

    public Task<Result<SaleDetails>> ChangeAsync(
        long saleId,
        long itemId,
        decimal quantity,
        string? notes,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                if (sale.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return SalesErrors.SaleModified;
                }

                var item = sale.Items.SingleOrDefault(candidate => candidate.Id == itemId);
                var oldValues = item is null ? null : SaleAudit.Values(item, sale);
                var changed = sale.ChangeItem(itemId, quantity, notes, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return SaleDetails.From(sale);
                }

                await sales.SaveAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.ItemChanged, saleId) with
                {
                    OldValues = oldValues,
                    NewValues = SaleAudit.Values(item!, sale),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);

    public Task<Result<SaleDetails>> RemoveAsync(
        long saleId,
        long itemId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var item = sale.Items.SingleOrDefault(candidate => candidate.Id == itemId);
                var oldValues = item is null ? null : SaleAudit.Values(item, sale);
                var discountIds = sale.Discounts.Select(applied => applied.DiscountId).ToList();
                var removed = sale.RemoveItem(itemId, timeProvider.GetUtcNow());

                if (removed.IsFailure)
                {
                    return removed.Error;
                }

                // La fila se elimina: el rastro queda en la auditoría.
                await sales.SaveAsync(sale, token);

                var newValues = SaleAudit.Totals(sale);

                // Quitar la última línea quita también los descuentos.
                if (sale.Discounts.Count < discountIds.Count)
                {
                    newValues["removedDiscountIds"] = discountIds;
                }

                audit.Write(SaleAudit.OnSale(SaleAudit.ItemRemoved, saleId) with
                {
                    OldValues = oldValues,
                    NewValues = newValues,
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);
}
