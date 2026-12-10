using BuenaOnda.Application.Reports;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Reports;

internal sealed class CollectionsQuery(BuenaOndaDbContext dbContext) : ICollectionsQuery
{
    public async Task<IReadOnlyList<CollectionCell>> GetCollectionCellsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        string timeZone,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<CollectionCell>(
                $"""
                WITH moves AS (
                    SELECT (paid_at AT TIME ZONE {timeZone})::date AS date, payment_method_id,
                        amount AS paid, 0::numeric AS refunded
                    FROM sale_payments
                    WHERE paid_at >= {start} AND paid_at < {end}
                    UNION ALL
                    SELECT (refund.confirmed_at AT TIME ZONE {timeZone})::date, line.payment_method_id,
                        0, line.amount
                    FROM sale_refund_payments line
                    JOIN sale_refunds refund ON refund.id = line.refund_id
                    WHERE refund.status = 'CONFIRMED'
                        AND refund.confirmed_at >= {start} AND refund.confirmed_at < {end}
                )
                SELECT moves.date AS date, moves.payment_method_id AS payment_method_id,
                    method.name AS payment_method_name,
                    SUM(moves.paid) AS paid, SUM(moves.refunded) AS refunded
                FROM moves
                JOIN payment_methods method ON method.id = moves.payment_method_id
                GROUP BY 1, 2, 3
                ORDER BY 1, 3
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DebtCell>> GetOpenDebtAsync(
        DateOnly today,
        string timeZone,
        CancellationToken cancellationToken = default)
    {
        const string Sql = """
            SELECT GREATEST({0} - (b.completed_at AT TIME ZONE {1})::date, 0) AS age_days,
                b.employee_id AS employee_id,
                CASE WHEN employee.id IS NULL THEN NULL
                    ELSE employee.first_name || ' ' || employee.last_name END AS employee_name,
                COUNT(*) AS debt_count, SUM(b.balance) AS amount
            FROM (BALANCES) b
            LEFT JOIN employees employee ON employee.id = b.employee_id
            WHERE b.balance > 0
            GROUP BY 1, 2, 3
            """;

        return await dbContext.Database
            .SqlQueryRaw<DebtCell>(Sql.Replace("BALANCES", SaleBalanceSql.Balances), today, timeZone)
            .ToListAsync(cancellationToken);
    }

    public async Task<PeriodDebtRaw> GetPeriodDebtAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        const string Sql =
                """
                SELECT
                    (SELECT COUNT(*) FROM (BALANCES) b
                        WHERE b.balance > 0 AND b.completed_at >= {0} AND b.completed_at < {1})
                        AS generated_count,
                    (SELECT COALESCE(SUM(b.balance), 0) FROM (BALANCES) b
                        WHERE b.balance > 0 AND b.completed_at >= {0} AND b.completed_at < {1})
                        AS generated_amount,
                    (SELECT COALESCE(SUM(p.amount), 0) FROM sale_payments p
                        JOIN sales s ON s.id = p.sale_id
                        WHERE s.status = 'COMPLETED' AND s.completed_at < {0}
                            AND p.paid_at >= {0} AND p.paid_at < {1})
                        AS debt_collected_amount,
                    (SELECT COALESCE(SUM(p.amount), 0) FROM sale_payments p
                        JOIN sales s ON s.id = p.sale_id
                        WHERE s.status = 'COMPLETED' AND s.completed_at >= {0} AND s.completed_at < {1})
                        - (SELECT COALESCE(SUM(line.amount), 0) FROM sale_refund_payments line
                        JOIN sale_refunds refund ON refund.id = line.refund_id
                        JOIN sales s ON s.id = refund.sale_id
                        WHERE refund.status = 'CONFIRMED'
                            AND s.status = 'COMPLETED' AND s.completed_at >= {0} AND s.completed_at < {1})
                        AS collected_from_period_sales,
                    (SELECT COALESCE(SUM(s.total_amount), 0) FROM sales s
                        WHERE s.status = 'COMPLETED' AND s.completed_at >= {0} AND s.completed_at < {1})
                        - (SELECT COALESCE(SUM(a.amount), 0) FROM sale_adjustments a
                        JOIN sales s ON s.id = a.sale_id
                        WHERE a.status = 'CONFIRMED' AND a.adjustment_type IN ('PRODUCT_VOID', 'COURTESY')
                            AND s.status = 'COMPLETED' AND s.completed_at >= {0} AND s.completed_at < {1})
                        AS period_net_sales
                """;

        return await dbContext.Database
            .SqlQueryRaw<PeriodDebtRaw>(Sql.Replace("BALANCES", SaleBalanceSql.Balances), start, end)
            .SingleAsync(cancellationToken);
    }
}
