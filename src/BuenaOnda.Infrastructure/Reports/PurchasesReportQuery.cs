using BuenaOnda.Application.Reports;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Reports;

internal sealed class PurchasesReportQuery(BuenaOndaDbContext dbContext) : IPurchasesReportQuery
{
    public async Task<IReadOnlyList<PurchasesBySupplier>> GetBySupplierAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<PurchasesBySupplier>(
                $"""
                SELECT supplier.id AS supplier_id, supplier.name AS name,
                    COUNT(*)::int AS order_count, SUM(o.total_amount) AS amount
                FROM purchase_orders o
                JOIN suppliers supplier ON supplier.id = o.supplier_id
                WHERE o.status = 'RECEIVED' AND o.received_at >= {start} AND o.received_at < {end}
                GROUP BY supplier.id, supplier.name
                ORDER BY SUM(o.total_amount) DESC, supplier.name
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PurchasesByIngredient>> GetByIngredientAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<PurchasesByIngredient>(
                $"""
                SELECT ingredient.id AS ingredient_id, ingredient.name AS name, ingredient.base_unit AS base_unit,
                    SUM(item.quantity) AS quantity, SUM(item.line_total_amount) AS amount
                FROM purchase_orders o
                JOIN purchase_order_items item ON item.purchase_order_id = o.id
                JOIN ingredients ingredient ON ingredient.id = item.ingredient_id
                WHERE o.status = 'RECEIVED' AND o.received_at >= {start} AND o.received_at < {end}
                GROUP BY ingredient.id, ingredient.name, ingredient.base_unit
                ORDER BY SUM(item.line_total_amount) DESC, ingredient.name
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductCostRow>> GetProductCostsAsync(
        CancellationToken cancellationToken = default) =>
        await dbContext.Database
            .SqlQuery<ProductCostRow>(
                $"""
                SELECT m.id AS menu_item_id, m.name AS name, m.price AS price,
                    CASE WHEN COUNT(r.id) = 0 OR BOOL_OR(ingredient.unit_price <= 0) THEN NULL
                        ELSE SUM(r.quantity_required * ingredient.unit_price) END AS cost_amount
                FROM menu_items m
                LEFT JOIN recipe_items r ON r.menu_item_id = m.id
                LEFT JOIN ingredients ingredient ON ingredient.id = r.ingredient_id
                GROUP BY m.id, m.name, m.price
                ORDER BY m.name
                """)
            .ToListAsync(cancellationToken);
}
