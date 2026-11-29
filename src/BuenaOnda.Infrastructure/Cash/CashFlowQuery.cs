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
}
