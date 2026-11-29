using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Cancela una solicitud pendiente de anulación o cortesía.
/// </summary>
public sealed class CancelAdjustment(
    ISaleRepository sales,
    IAdjustmentRepository adjustments,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<AdjustmentDetails>> ExecuteAsync(
        long adjustmentId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<AdjustmentDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("La cancelación requiere un usuario autenticado.");
                var role = currentUser.Role
                    ?? throw new InvalidOperationException("La cancelación requiere el rol del usuario.");

                if (await adjustments.FindSaleIdAsync(adjustmentId, token) is not { } saleId)
                {
                    return AdjustmentErrors.NotFound;
                }

                // El ajuste se lee con su venta bloqueada: no puede confirmarse mientras se cancela.
                var sale = await sales.LockAsync(saleId, token)
                    ?? throw new InvalidOperationException("La venta del ajuste ya no existe.");
                var cancelled = sale.CancelAdjustment(adjustmentId, userId, role, timeProvider.GetUtcNow());

                if (cancelled.IsFailure)
                {
                    return cancelled.Error;
                }

                await sales.SaveAsync(sale, token);
                audit.Write(AdjustmentAudit.On(AdjustmentAudit.Cancelled, adjustmentId) with
                {
                    OldValues = AdjustmentAudit.Status(AdjustmentStatus.Pending),
                    NewValues = AdjustmentAudit.Values(cancelled.Value),
                });

                return AdjustmentDetails.From(cancelled.Value);
            },
            cancellationToken);
}
