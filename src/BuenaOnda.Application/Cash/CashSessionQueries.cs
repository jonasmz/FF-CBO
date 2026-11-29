using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Consulta de sesiones de caja.
/// </summary>
public sealed class CashSessionQueries(ICashSessionRepository sessions)
{
    public async Task<Page<CashSessionDetails>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await sessions.ListAsync(page, cancellationToken);

        return new Page<CashSessionDetails>([.. found.Items.Select(CashSessionDetails.From)], found.Total);
    }

    public async Task<Result<CashSessionDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var session = await sessions.FindAsync(id, cancellationToken);

        return session is null ? CashErrors.SessionNotFound : CashSessionDetails.From(session);
    }

    public async Task<Result<CashSessionDetails>> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        var session = await sessions.FindOpenAsync(cancellationToken);

        return session is null ? CashErrors.NoOpenSession : CashSessionDetails.From(session);
    }
}
