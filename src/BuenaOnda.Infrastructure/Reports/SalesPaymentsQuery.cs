using BuenaOnda.Application.Common;
using BuenaOnda.Application.Reports;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Reports;

internal sealed class SalesPaymentsQuery(BuenaOndaDbContext dbContext) : ISalesPaymentsQuery
{
    // Parámetros: {0} desde, {1} hasta, {2} estado, {3} solo con deuda, {4} medio de pago, {5} empleado.
    private const string Where = """
        WHERE ((s.status = 'COMPLETED' AND s.completed_at >= {0} AND s.completed_at < {1})
                OR EXISTS (SELECT 1 FROM sale_payments p
                           WHERE p.sale_id = s.id AND p.paid_at >= {0} AND p.paid_at < {1}))
            AND ({2}::text IS NULL OR s.status = {2}::text)
            AND ({4}::bigint IS NULL
                OR EXISTS (SELECT 1 FROM sale_payments p WHERE p.sale_id = s.id AND p.payment_method_id = {4}::bigint))
            AND ({5}::bigint IS NULL OR s.employee_id = {5}::bigint)
            AND (NOT {3}::boolean OR s.id IN (SELECT d.sale_id FROM (BALANCES) d WHERE d.balance > 0))
        """;

    public async Task<Page<SalePaymentsSaleRow>> ListSalesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        SalesPaymentsFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var where = Where.Replace("BALANCES", SaleBalanceSql.Balances);
        object[] args =
        [
            from.ToUniversalTime(), to.ToUniversalTime(), (object?)filter.Status ?? DBNull.Value, filter.WithDebt,
            (object?)filter.PaymentMethodId ?? DBNull.Value, (object?)filter.EmployeeId ?? DBNull.Value, page.Skip, page.PageSize,
        ];

        var countSql = string.Concat("SELECT COUNT(*)::int AS \"Value\" FROM sales s ", where);

        var total = await dbContext.Database
            .SqlQueryRaw<int>(countSql, args)
            .SingleAsync(cancellationToken);

        var rows = await dbContext.Database
            .SqlQueryRaw<SalePaymentsSaleRow>(
                """
                SELECT s.id AS id, COALESCE(s.completed_at, s.opened_at) AS date, s.sale_type AS sale_type,
                    dining.table_number AS table_number, s.employee_id AS employee_id,
                    CASE WHEN employee.id IS NULL THEN NULL
                        ELSE employee.first_name || ' ' || employee.last_name END AS employee_name,
                    s.status AS status, s.total_amount AS total_amount,
                    COALESCE((SELECT SUM(a.amount) FROM sale_adjustments a
                              WHERE a.sale_id = s.id AND a.status = 'CONFIRMED'), 0) AS adjusted_amount,
                    COALESCE((SELECT SUM(p.amount) FROM sale_payments p WHERE p.sale_id = s.id), 0) AS paid_amount,
                    COALESCE((SELECT SUM(line.amount) FROM sale_refund_payments line
                              JOIN sale_refunds refund ON refund.id = line.refund_id
                              WHERE refund.sale_id = s.id AND refund.status = 'CONFIRMED'), 0) AS refunded_amount
                FROM sales s
                LEFT JOIN dining_tables dining ON dining.id = s.table_id
                LEFT JOIN employees employee ON employee.id = s.employee_id
                WHERECLAUSE
                ORDER BY COALESCE(s.completed_at, s.opened_at) DESC, s.id DESC
                OFFSET {6} LIMIT {7}
                """.Replace("WHERECLAUSE", where),
                args)
            .ToListAsync(cancellationToken);

        return new Page<SalePaymentsSaleRow>(rows, total);
    }

    public async Task<IReadOnlyList<SalePaymentRow>> GetPaymentsAsync(
        IReadOnlyCollection<long> saleIds,
        CancellationToken cancellationToken = default)
    {
        if (saleIds.Count == 0)
        {
            return [];
        }

        var ids = saleIds.ToArray();

        return await dbContext.Database
            .SqlQuery<SalePaymentRow>(
                $"""
                SELECT p.sale_id AS sale_id, p.id AS id, p.paid_at AS paid_at,
                    p.payment_method_id AS payment_method_id, method.name AS payment_method_name,
                    p.amount AS amount, p.reference AS reference,
                    p.recorded_by_user_id AS user_id, usr.user_name AS user_name,
                    p.cash_register_session_id AS cash_register_session_id
                FROM sale_payments p
                JOIN payment_methods method ON method.id = p.payment_method_id
                JOIN users usr ON usr.id = p.recorded_by_user_id
                WHERE p.sale_id = ANY({ids})
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SaleItemRow>> GetItemsAsync(
        IReadOnlyCollection<long> saleIds,
        CancellationToken cancellationToken = default)
    {
        if (saleIds.Count == 0)
        {
            return [];
        }

        var ids = saleIds.ToArray();

        return await dbContext.Database
            .SqlQuery<SaleItemRow>(
                $"""
                SELECT item.sale_id AS sale_id, item.menu_item_id AS menu_item_id, item.item_name AS name,
                    item.quantity - COALESCE(voided.quantity, 0) AS quantity, item.unit_price AS unit_price,
                    item.line_total_amount - COALESCE(voided.amount, 0) AS amount
                FROM sale_items AS item
                LEFT JOIN (
                    SELECT sale_item_id, SUM(quantity) AS quantity, SUM(amount) AS amount
                    FROM sale_adjustments
                    WHERE status = 'CONFIRMED' AND adjustment_type = 'PRODUCT_VOID' AND sale_item_id IS NOT NULL
                    GROUP BY sale_item_id
                ) AS voided ON voided.sale_item_id = item.id
                WHERE item.sale_id = ANY({ids}) AND item.quantity - COALESCE(voided.quantity, 0) > 0
                ORDER BY item.sale_id, item.id
                """)
            .ToListAsync(cancellationToken);
    }
}
