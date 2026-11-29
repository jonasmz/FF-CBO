using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Aplica y quita descuentos. Cada operación bloquea la venta, así que las simultáneas se ordenan.
/// </summary>
public sealed class SaleDiscountOperations(
    ISaleRepository sales,
    IDiscountRepository discounts,
    IRestaurantCalendar calendar,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SaleDetails>> ApplyAsync(
        long saleId,
        long discountId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var discount = await discounts.FindAsync(discountId, token);

                if (discount is null)
                {
                    return SalesErrors.DiscountNotFound;
                }

                var applied = sale.ApplyDiscount(discount, calendar.Today, timeProvider.GetUtcNow());

                if (applied.IsFailure)
                {
                    return applied.Error;
                }

                await sales.SaveAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.DiscountApplied, saleId) with
                {
                    NewValues = SaleAudit.Values(applied.Value, sale),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);

    public Task<Result<SaleDetails>> RemoveAsync(
        long saleId,
        long discountId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var applied = sale.Discounts.SingleOrDefault(candidate => candidate.DiscountId == discountId);
                var oldValues = applied is null ? null : SaleAudit.Values(applied, sale);
                var removed = sale.RemoveDiscount(discountId, timeProvider.GetUtcNow());

                if (removed.IsFailure)
                {
                    return removed.Error;
                }

                await sales.SaveAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.DiscountRemoved, saleId) with
                {
                    OldValues = oldValues,
                    NewValues = SaleAudit.Totals(sale),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);
}
