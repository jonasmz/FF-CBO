using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Cancela una venta abierta y sus ajustes pendientes. No toca la caja ni el stock.
/// </summary>
public sealed class CancelSale(
    ISaleRepository sales,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SaleDetails>> ExecuteAsync(
        long saleId,
        string reason,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                // Bloqueada: no puede cobrarse ni completarse mientras se cancela.
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var oldValues = SaleAudit.Status(sale);
                var pending = sale.Adjustments
                    .Where(adjustment => adjustment.Status == AdjustmentStatus.Pending)
                    .ToList();
                var cancelled = sale.Cancel(reason, timeProvider.GetUtcNow());

                if (cancelled.IsFailure)
                {
                    return cancelled.Error;
                }

                await sales.SaveAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.Cancelled, saleId) with
                {
                    OldValues = oldValues,
                    NewValues = SaleAudit.Cancellation(sale),
                });

                foreach (var adjustment in pending)
                {
                    audit.Write(AdjustmentAudit.On(AdjustmentAudit.Cancelled, adjustment.Id) with
                    {
                        OldValues = AdjustmentAudit.Status(AdjustmentStatus.Pending),
                        NewValues = AdjustmentAudit.Values(adjustment),
                    });
                }

                return SaleDetails.From(sale);
            },
            cancellationToken);
}
