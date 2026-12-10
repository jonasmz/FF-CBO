using BuenaOnda.Application.Reports;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Reports;

internal sealed class SalesReportQuery(BuenaOndaDbContext dbContext) : ISalesReportQuery
{
    public async Task<SalesReportRaw> GetTotalsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<SalesReportRaw>(
                $"""
                SELECT
                    (SELECT COUNT(*) FROM sales
                        WHERE status = 'COMPLETED' AND completed_at >= {start} AND completed_at < {end})
                        AS sales_count,
                    (SELECT COALESCE(SUM(subtotal_amount), 0) FROM sales
                        WHERE status = 'COMPLETED' AND completed_at >= {start} AND completed_at < {end})
                        AS subtotal_amount,
                    (SELECT COALESCE(SUM(discount_amount), 0) FROM sales
                        WHERE status = 'COMPLETED' AND completed_at >= {start} AND completed_at < {end})
                        AS discount_amount,
                    (SELECT COALESCE(SUM(total_amount), 0) FROM sales
                        WHERE status = 'COMPLETED' AND completed_at >= {start} AND completed_at < {end})
                        AS total_amount,
                    (SELECT COUNT(*) FROM sale_adjustments
                        WHERE status = 'CONFIRMED' AND adjustment_type = 'PRODUCT_VOID'
                            AND confirmed_at >= {start} AND confirmed_at < {end}) AS void_count,
                    (SELECT COALESCE(SUM(amount), 0) FROM sale_adjustments
                        WHERE status = 'CONFIRMED' AND adjustment_type = 'PRODUCT_VOID'
                            AND confirmed_at >= {start} AND confirmed_at < {end}) AS void_amount,
                    (SELECT COUNT(*) FROM sale_adjustments
                        WHERE status = 'CONFIRMED' AND adjustment_type = 'COURTESY'
                            AND confirmed_at >= {start} AND confirmed_at < {end}) AS courtesy_count,
                    (SELECT COALESCE(SUM(amount), 0) FROM sale_adjustments
                        WHERE status = 'CONFIRMED' AND adjustment_type = 'COURTESY'
                            AND confirmed_at >= {start} AND confirmed_at < {end}) AS courtesy_amount,
                    (SELECT COUNT(*) FROM sale_refunds
                        WHERE status = 'CONFIRMED' AND confirmed_at >= {start} AND confirmed_at < {end})
                        AS refund_count,
                    (SELECT COALESCE(SUM(total_amount), 0) FROM sale_refunds
                        WHERE status = 'CONFIRMED' AND confirmed_at >= {start} AND confirmed_at < {end})
                        AS refund_amount
                """)
            .SingleAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TopProduct>> GetTopProductsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<TopProduct>(
                $"""
                SELECT item.menu_item_id, MAX(item.item_name) AS name,
                    SUM(item.quantity - COALESCE(voided.quantity, 0)) AS quantity,
                    SUM(item.line_total_amount - COALESCE(voided.amount, 0)) AS amount
                FROM sale_items AS item
                JOIN sales AS sale ON sale.id = item.sale_id
                LEFT JOIN (
                    SELECT sale_item_id, SUM(quantity) AS quantity, SUM(amount) AS amount
                    FROM sale_adjustments
                    WHERE status = 'CONFIRMED' AND adjustment_type = 'PRODUCT_VOID' AND sale_item_id IS NOT NULL
                    GROUP BY sale_item_id
                ) AS voided ON voided.sale_item_id = item.id
                WHERE sale.status = 'COMPLETED' AND sale.completed_at >= {start} AND sale.completed_at < {end}
                GROUP BY item.menu_item_id
                HAVING SUM(item.quantity - COALESCE(voided.quantity, 0)) > 0
                ORDER BY quantity DESC, amount DESC, name
                LIMIT {limit}
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DailySales>> GetDailySalesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        string timeZone,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<DailySales>(
                $"""
                SELECT (completed_at AT TIME ZONE {timeZone})::date AS date,
                    COUNT(*) AS sales_count, SUM(total_amount) AS total_amount
                FROM sales
                WHERE status = 'COMPLETED' AND completed_at >= {start} AND completed_at < {end}
                GROUP BY 1
                ORDER BY 1
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NetSalesCell>> GetNetSalesCellsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        string timeZone,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<NetSalesCell>(
                $"""
                WITH net AS (
                    SELECT id AS sale_id, 1 AS sales_count, total_amount AS amount
                    FROM sales
                    WHERE status = 'COMPLETED' AND completed_at >= {start} AND completed_at < {end}
                    UNION ALL
                    SELECT sale_id, 0, -amount
                    FROM sale_adjustments
                    WHERE status = 'CONFIRMED' AND adjustment_type IN ('PRODUCT_VOID', 'COURTESY')
                        AND confirmed_at >= {start} AND confirmed_at < {end}
                )
                SELECT sale.sale_type AS sale_type,
                    sale.employee_id AS employee_id,
                    CASE WHEN employee.id IS NULL THEN NULL
                        ELSE employee.first_name || ' ' || employee.last_name END AS employee_name,
                    main_payment.payment_method_id AS payment_method_id,
                    method.name AS payment_method_name,
                    EXTRACT(HOUR FROM sale.completed_at AT TIME ZONE {timeZone})::int AS hour,
                    EXTRACT(ISODOW FROM sale.completed_at AT TIME ZONE {timeZone})::int AS iso_weekday,
                    SUM(net.sales_count) AS sales_count,
                    SUM(net.amount) AS net_amount
                FROM net
                JOIN sales AS sale ON sale.id = net.sale_id
                LEFT JOIN employees AS employee ON employee.id = sale.employee_id
                LEFT JOIN LATERAL (
                    SELECT payment_method_id
                    FROM sale_payments
                    WHERE sale_id = sale.id
                    GROUP BY payment_method_id
                    ORDER BY SUM(amount) DESC, payment_method_id
                    LIMIT 1
                ) AS main_payment ON TRUE
                LEFT JOIN payment_methods AS method ON method.id = main_payment.payment_method_id
                GROUP BY 1, 2, 3, 4, 5, 6, 7
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CategorySales>> GetCategorySalesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<CategorySales>(
                $"""
                SELECT category.id AS category_id, MAX(category.name) AS name,
                    SUM(item.quantity - COALESCE(voided.quantity, 0)) AS quantity,
                    SUM(item.line_total_amount - COALESCE(voided.amount, 0)) AS amount
                FROM sale_items AS item
                JOIN sales AS sale ON sale.id = item.sale_id
                JOIN menu_items AS menu_item ON menu_item.id = item.menu_item_id
                JOIN categories AS category ON category.id = menu_item.category_id
                LEFT JOIN (
                    SELECT sale_item_id, SUM(quantity) AS quantity, SUM(amount) AS amount
                    FROM sale_adjustments
                    WHERE status = 'CONFIRMED' AND adjustment_type = 'PRODUCT_VOID' AND sale_item_id IS NOT NULL
                    GROUP BY sale_item_id
                ) AS voided ON voided.sale_item_id = item.id
                WHERE sale.status = 'COMPLETED' AND sale.completed_at >= {start} AND sale.completed_at < {end}
                GROUP BY category.id
                ORDER BY amount DESC, name
                """)
            .ToListAsync(cancellationToken);
    }
}
