using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Abre la caja, a nombre del usuario de la solicitud.
/// </summary>
public sealed class OpenCashSession(
    ICashSessionRepository sessions,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<CashSessionDetails>> ExecuteAsync(
        decimal openingAmount,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<CashSessionDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("La apertura requiere un usuario autenticado.");
                var opened = CashRegisterSession.Open(openingAmount, userId, timeProvider.GetUtcNow());

                if (opened.IsFailure)
                {
                    return opened.Error;
                }

                // El índice único cubre las aperturas simultáneas; esta consulta da el motivo preciso.
                if (await sessions.FindOpenAsync(token) is not null)
                {
                    return CashErrors.SessionAlreadyOpen;
                }

                var session = opened.Value;

                await sessions.AddAsync(session, token);
                audit.Write(CashAudit.OnSession(CashAudit.SessionOpened, session.Id) with
                {
                    NewValues = CashAudit.Values(session),
                });

                return CashSessionDetails.From(session);
            },
            cancellationToken);
}
