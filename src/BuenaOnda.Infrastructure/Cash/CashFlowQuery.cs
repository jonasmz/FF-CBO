using BuenaOnda.Application.Cash;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Cash;

internal sealed class CashFlowQuery(BuenaOndaDbContext dbContext) : ICashFlowQuery
{
    public async Task<CashFlow> GetAsync(long sessionId, CancellationToken cancellationToken = default)
    {
        // En SQL: EF no suma una propiedad convertida a Money.
        var cashPayments = await dbContext.Database
            .SqlQuery<decimal>(
                $"""
                SELECT COALESCE(SUM(payment.amount), 0) AS "Value"
                FROM sale_payments AS payment
                JOIN payment_methods AS method ON method.id = payment.payment_method_id
                WHERE payment.cash_register_session_id = {sessionId} AND method.affects_cash_balance
                """)
            .SingleAsync(cancellationToken);
        var cashRefunds = await dbContext.Database
            .SqlQuery<decimal>(
                $"""
                SELECT COALESCE(SUM(refund.amount), 0) AS "Value"
                FROM sale_refund_payments AS refund
                JOIN payment_methods AS method ON method.id = refund.payment_method_id
                WHERE refund.cash_register_session_id = {sessionId} AND method.affects_cash_balance
                """)
            .SingleAsync(cancellationToken);
        var manualNet = await dbContext.Database
            .SqlQuery<decimal>(
                $"""
                SELECT COALESCE(SUM(amount), 0) AS "Value"
                FROM cash_register_entries
                WHERE cash_register_session_id = {sessionId}
                    AND entry_type IN ({CashEntryConfiguration.CashIn}, {CashEntryConfiguration.CashOut})
                """)
            .SingleAsync(cancellationToken);

        return new CashFlow(Money.From(cashPayments), Money.From(cashRefunds), Money.From(manualNet));
    }

    public async Task<IReadOnlyList<PaymentMethodTotals>> GetTotalsByPaymentMethodAsync(
        long sessionId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Database
            .SqlQuery<PaymentMethodTotals>(
                $"""
                SELECT method.id AS payment_method_id, method.code, method.name, method.affects_cash_balance,
                    SUM(movement.paid) AS payments_amount, SUM(movement.refunded) AS refunds_amount
                FROM (
                    SELECT payment_method_id, amount AS paid, 0 AS refunded
                    FROM sale_payments
                    WHERE cash_register_session_id = {sessionId}
                    UNION ALL
                    SELECT payment_method_id, 0, amount
                    FROM sale_refund_payments
                    WHERE cash_register_session_id = {sessionId}
                ) AS movement
                JOIN payment_methods AS method ON method.id = movement.payment_method_id
                GROUP BY method.id
                """)
            .OrderBy(totals => totals.Name)
            .ToListAsync(cancellationToken);

    public async Task<CashEntryTotals> GetEntryTotalsAsync(
        long sessionId,
        CancellationToken cancellationToken = default)
    {
        var byType = await dbContext.Database
            .SqlQuery<EntryTypeTotal>(
                $"""
                SELECT entry_type, SUM(amount) AS amount
                FROM cash_register_entries
                WHERE cash_register_session_id = {sessionId}
                GROUP BY entry_type
                """)
            .ToDictionaryAsync(total => total.EntryType, total => total.Amount, cancellationToken);

        Money Total(string entryType) => Money.From(byType.GetValueOrDefault(entryType));

        return new CashEntryTotals(
            Total(CashEntryConfiguration.Sale),
            Total(CashEntryConfiguration.ProductVoid),
            Total(CashEntryConfiguration.Courtesy),
            Total(CashEntryConfiguration.Refund),
            Total(CashEntryConfiguration.CashIn),
            Total(CashEntryConfiguration.CashOut));
    }

    private sealed record EntryTypeTotal(string EntryType, decimal Amount);
}
