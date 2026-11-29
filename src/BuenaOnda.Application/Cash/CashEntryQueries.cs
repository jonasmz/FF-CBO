using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Consulta del libro de caja.
/// </summary>
public sealed class CashEntryQueries(ICashSessionRepository sessions, ICashLedger ledger)
{
    public async Task<Result<Page<CashEntryDetails>>> ListAsync(
        long sessionId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        if (await sessions.FindAsync(sessionId, cancellationToken) is null)
        {
            return CashErrors.SessionNotFound;
        }

        var found = await ledger.ListAsync(sessionId, page, cancellationToken);

        return new Page<CashEntryDetails>([.. found.Items.Select(CashEntryDetails.From)], found.Total);
    }
}
