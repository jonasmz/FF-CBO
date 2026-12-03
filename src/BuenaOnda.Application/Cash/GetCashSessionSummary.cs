using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Arqueo completo de una sesión, abierta o cerrada. No modifica nada. Un CASHIER solo consulta la abierta.
/// </summary>
public sealed class GetCashSessionSummary(
    ICashSessionRepository sessions,
    ICashFlowQuery cashFlow,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork)
{
    public Task<Result<CashSessionSummary>> ExecuteAsync(
        long sessionId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<CashSessionSummary>(
            async token =>
            {
                // Bloqueada: los totales salen de varias consultas y deben cuadrar entre sí.
                var session = await sessions.LockAsync(sessionId, token);

                if (session is null)
                {
                    return CashErrors.SessionNotFound;
                }

                if (currentUser.Role != Role.Admin && session.Status != CashSessionStatus.Open)
                {
                    return CashErrors.SummaryAdminOnly;
                }

                var flow = await cashFlow.GetAsync(sessionId, token);

                return new CashSessionSummary(
                    CashSessionDetails.From(session),
                    await cashFlow.GetTotalsByPaymentMethodAsync(sessionId, token),
                    flow,
                    session.ExpectedCash(flow).Amount,
                    await cashFlow.GetEntryTotalsAsync(sessionId, token));
            },
            cancellationToken);
}
