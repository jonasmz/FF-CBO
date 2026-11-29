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
        var manualNet = await dbContext.Database
            .SqlQuery<decimal>(
                $"""
                SELECT COALESCE(SUM(amount), 0) AS "Value"
                FROM cash_register_entries
                WHERE cash_register_session_id = {sessionId}
                    AND entry_type IN ({CashEntryConfiguration.CashIn}, {CashEntryConfiguration.CashOut})
                """)
            .SingleAsync(cancellationToken);

        return new CashFlow(Money.From(manualNet));
    }
}
