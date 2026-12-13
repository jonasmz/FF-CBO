using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Agrega, cambia y quita combos. Cada operación bloquea la venta, así que las simultáneas se ordenan.
/// </summary>
public sealed class SaleComboOperations(
    ISaleRepository sales,
    IComboRepository combos,
    IMenuItemRepository menuItems,
    ICategoryRepository categories,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SaleDetails>> AddAsync(
        long saleId,
        long comboId,
        int quantity,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var combo = await combos.FindAsync(comboId, token);

                if (combo is null)
                {
                    return CatalogErrors.ComboNotFound;
                }

                var products = new List<MenuItem>();
                var productCategories = new Dictionary<long, Category>();

                foreach (var comboItem in combo.Items)
                {
                    var product = await menuItems.FindAsync(comboItem.MenuItemId, token)
                        ?? throw new InvalidOperationException("El combo tiene un producto inexistente.");

                    if (!productCategories.ContainsKey(product.CategoryId))
                    {
                        productCategories[product.CategoryId] =
                            await categories.FindAsync(product.CategoryId, token)
                            ?? throw new InvalidOperationException("El producto no tiene categoría.");
                    }

                    products.Add(product);
                }

                var added = sale.AddCombo(
                    combo, products, [.. productCategories.Values], quantity, timeProvider.GetUtcNow());

                if (added.IsFailure)
                {
                    return added.Error;
                }

                await sales.SaveAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.ComboAdded, saleId) with
                {
                    NewValues = SaleAudit.Values(added.Value, sale),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);

    public Task<Result<SaleDetails>> ChangeAsync(
        long saleId,
        long saleComboId,
        int quantity,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var saleCombo = sale.Combos.SingleOrDefault(candidate => candidate.Id == saleComboId);
                var oldValues = saleCombo is null ? null : SaleAudit.Values(saleCombo, sale);
                var changed = sale.ChangeCombo(saleComboId, quantity, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return SaleDetails.From(sale);
                }

                await sales.SaveAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.ComboChanged, saleId) with
                {
                    OldValues = oldValues,
                    NewValues = SaleAudit.Values(saleCombo!, sale),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);

    public Task<Result<SaleDetails>> RemoveAsync(
        long saleId,
        long saleComboId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var saleCombo = sale.Combos.SingleOrDefault(candidate => candidate.Id == saleComboId);
                var oldValues = saleCombo is null ? null : SaleAudit.Values(saleCombo, sale);
                var removed = sale.RemoveCombo(saleComboId, timeProvider.GetUtcNow());

                if (removed.IsFailure)
                {
                    return removed.Error;
                }

                // Las filas se eliminan: el rastro queda en la auditoría.
                await sales.SaveAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.ComboRemoved, saleId) with
                {
                    OldValues = oldValues,
                    NewValues = SaleAudit.Totals(sale),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);
}
