using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Registra un ingreso o un egreso manual de efectivo a nombre del usuario de la solicitud.
/// </summary>
public sealed class RecordCashMovement(
    ICashSessionRepository sessions,
    ICashLedger ledger,
    ICashFlowQuery cashFlow,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    /// <param name="sessionId">Sesión de caja.</param>
    /// <param name="type">Ingreso o egreso.</param>
    /// <param name="amount">Importe, mayor que 0.</param>
    /// <param name="description">Motivo del movimiento.</param>
    /// <param name="cancellationToken">Cancelación de la operación.</param>
    public Task<Result<CashEntryDetails>> ExecuteAsync(
        long sessionId,
        CashEntryType type,
        decimal amount,
        string description,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<CashEntryDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("El movimiento requiere un usuario autenticado.");

                // Bloqueada: no puede cerrarse ni recibir otro asiento mientras se valida el efectivo.
                var session = await sessions.LockAsync(sessionId, token);

                if (session is null)
                {
                    return CashErrors.SessionNotFound;
                }

                var flow = await cashFlow.GetAsync(sessionId, token);
                var recorded = session.RecordMovement(
                    type, amount, description, flow, userId, timeProvider.GetUtcNow());

                if (recorded.IsFailure)
                {
                    return recorded.Error;
                }

                var entry = recorded.Value;
                var previousCash = session.ExpectedCash(flow).Amount;

                await ledger.AddAsync(entry, token);
                audit.Write(CashAudit.OnSession(CashAudit.MovementRecorded, sessionId) with
                {
                    OldValues = new Dictionary<string, object?> { ["expectedCashAmount"] = previousCash },
                    NewValues = CashAudit.Values(entry, previousCash + entry.Amount.Amount),
                });

                return CashEntryDetails.From(entry);
            },
            cancellationToken);
}
