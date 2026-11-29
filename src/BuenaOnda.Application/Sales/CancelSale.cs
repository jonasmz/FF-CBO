using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Cancela una venta abierta. No toca la caja ni el stock.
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

                return SaleDetails.From(sale);
            },
            cancellationToken);
}
