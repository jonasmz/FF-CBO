using BuenaOnda.Application.Reports;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Reports;

internal sealed class CashReportQuery(BuenaOndaDbContext dbContext) : ICashReportQuery
{
    public async Task<IReadOnlyList<CashSessionReportRow>> GetClosedSessionsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<CashSessionReportRow>(
                $"""
                SELECT s.id AS id, s.opened_at AS opened_at, s.closed_at AS closed_at,
                    opener.user_name AS opened_by_user_name, closer.user_name AS closed_by_user_name,
                    s.opening_amount AS opening_amount, s.expected_closing_amount AS expected_closing_amount,
                    s.counted_closing_amount AS counted_closing_amount, s.difference_amount AS difference_amount
                FROM cash_register_sessions s
                JOIN users opener ON opener.id = s.opened_by_user_id
                JOIN users closer ON closer.id = s.closed_by_user_id
                WHERE s.status = 'CLOSED' AND s.closed_at >= {start} AND s.closed_at < {end}
                ORDER BY s.closed_at, s.id
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CashMovementsByUser>> GetManualMovementsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var start = from.ToUniversalTime();
        var end = to.ToUniversalTime();

        return await dbContext.Database
            .SqlQuery<CashMovementsByUser>(
                $"""
                SELECT usr.id AS user_id, usr.user_name AS user_name,
                    (COUNT(*) FILTER (WHERE e.entry_type = 'CASH_IN'))::int AS cash_in_count,
                    COALESCE(SUM(e.amount) FILTER (WHERE e.entry_type = 'CASH_IN'), 0) AS cash_in_amount,
                    (COUNT(*) FILTER (WHERE e.entry_type = 'CASH_OUT'))::int AS cash_out_count,
                    COALESCE(-SUM(e.amount) FILTER (WHERE e.entry_type = 'CASH_OUT'), 0) AS cash_out_amount
                FROM cash_register_entries e
                JOIN cash_register_sessions s ON s.id = e.cash_register_session_id
                JOIN users usr ON usr.id = e.recorded_by_user_id
                WHERE e.entry_type IN ('CASH_IN', 'CASH_OUT') AND s.status = 'CLOSED'
                    AND s.closed_at >= {start} AND s.closed_at < {end}
                GROUP BY usr.id, usr.user_name
                ORDER BY usr.user_name
                """)
            .ToListAsync(cancellationToken);
    }
}
