using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Cierra la caja con su arqueo, a nombre del usuario de la solicitud.
/// </summary>
public sealed class CloseCashSession(
    ICashSessionRepository sessions,
    ICashFlowQuery cashFlow,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    /// <param name="sessionId">Sesión de caja.</param>
    /// <param name="countedAmount">Efectivo contado.</param>
    /// <param name="cancellationToken">Cancelación de la operación.</param>
    public Task<Result<CashSessionDetails>> ExecuteAsync(
        long sessionId,
        decimal countedAmount,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<CashSessionDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("El cierre requiere un usuario autenticado.");

                // Bloqueada: ningún asiento puede entrar entre el cálculo del esperado y el cierre.
                var session = await sessions.LockAsync(sessionId, token);

                if (session is null)
                {
                    return CashErrors.SessionNotFound;
                }

                var flow = await cashFlow.GetAsync(sessionId, token);
                var oldValues = CashAudit.Values(session);
                var closed = session.Close(countedAmount, flow, userId, timeProvider.GetUtcNow());

                if (closed.IsFailure)
                {
                    return closed.Error;
                }

                audit.Write(CashAudit.OnSession(CashAudit.SessionClosed, sessionId) with
                {
                    OldValues = oldValues,
                    NewValues = CashAudit.Values(session),
                });

                return CashSessionDetails.From(session);
            },
            cancellationToken);
}
