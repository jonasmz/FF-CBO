using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Solicita un reintegro, a nombre del usuario de la solicitud. No toca la caja ni el stock.
/// </summary>
public sealed class RequestRefund(
    ISaleRepository sales,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<RefundDetails>> ExecuteAsync(
        long saleId,
        IReadOnlyCollection<RefundLine> lines,
        string reason,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<RefundDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("La solicitud requiere un usuario autenticado.");

                // Bloqueada: los límites se comprueban sin que la venta cambie a la vez.
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var requested = sale.RequestRefund(lines, reason, userId, timeProvider.GetUtcNow());

                if (requested.IsFailure)
                {
                    return requested.Error;
                }

                await sales.SaveAsync(sale, token);
                var refund = requested.Value;
                audit.Write(RefundAudit.On(RefundAudit.Requested, refund.Id) with
                {
                    NewValues = RefundAudit.Values(refund),
                });

                return RefundDetails.From(refund);
            },
            cancellationToken);
}
