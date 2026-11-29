using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Consulta de sesiones de caja.
/// </summary>
public sealed class CashSessionQueries(ICashSessionRepository sessions)
{
    public async Task<Result<CashSessionDetails>> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        var session = await sessions.FindOpenAsync(cancellationToken);

        return session is null ? CashErrors.NoOpenSession : CashSessionDetails.From(session);
    }
}
