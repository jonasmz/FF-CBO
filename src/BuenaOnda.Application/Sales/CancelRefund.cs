using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Cancela una solicitud pendiente de reintegro.
/// </summary>
public sealed class CancelRefund(
    ISaleRepository sales,
    IRefundRepository refunds,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<RefundDetails>> ExecuteAsync(
        long refundId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<RefundDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("La cancelación requiere un usuario autenticado.");
                var role = currentUser.Role
                    ?? throw new InvalidOperationException("La cancelación requiere el rol del usuario.");

                if (await refunds.FindSaleIdAsync(refundId, token) is not { } saleId)
                {
                    return RefundErrors.NotFound;
                }

                // El reintegro se lee con su venta bloqueada: no puede confirmarse mientras se cancela.
                var sale = await sales.LockAsync(saleId, token)
                    ?? throw new InvalidOperationException("La venta del reintegro ya no existe.");
                var cancelled = sale.CancelRefund(refundId, userId, role, timeProvider.GetUtcNow());

                if (cancelled.IsFailure)
                {
                    return cancelled.Error;
                }

                await sales.SaveAsync(sale, token);
                audit.Write(RefundAudit.On(RefundAudit.Cancelled, refundId) with
                {
                    OldValues = RefundAudit.Status(RefundStatus.Pending),
                    NewValues = RefundAudit.Values(cancelled.Value),
                });

                return RefundDetails.From(cancelled.Value);
            },
            cancellationToken);
}
