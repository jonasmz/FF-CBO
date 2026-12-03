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
}
