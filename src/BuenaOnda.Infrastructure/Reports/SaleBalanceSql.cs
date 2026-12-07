namespace BuenaOnda.Infrastructure.Reports;

/// <summary>
/// Única definición en SQL del saldo de una venta completada: total menos ajustes confirmados menos cobros
/// (lo mismo que <c>Sale.BalanceAmount</c>). La comparten el filtro de ventas con deuda y los reportes (RN-11-10).
/// </summary>
internal static class SaleBalanceSql
{
    /// <summary>Subconsulta con una fila por venta completada: sale_id, employee_id, completed_at y balance.</summary>
    public const string Balances = """
        SELECT s.id AS sale_id, s.employee_id, s.completed_at,
            s.total_amount
                - COALESCE((SELECT SUM(a.amount) FROM sale_adjustments a
                            WHERE a.sale_id = s.id AND a.status = 'CONFIRMED'), 0)
                - COALESCE((SELECT SUM(p.amount) FROM sale_payments p WHERE p.sale_id = s.id), 0) AS balance
        FROM sales s
        WHERE s.status = 'COMPLETED'
        """;

    /// <summary>Ids de las ventas completadas con saldo positivo.</summary>
    public const string DebtSaleIds =
        $"SELECT b.sale_id AS \"Value\" FROM ({Balances}) b WHERE b.balance > 0";
}
