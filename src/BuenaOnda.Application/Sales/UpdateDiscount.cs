using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Cambia los datos y el estado de un descuento. Las ventas abiertas que lo tienen toman el valor nuevo la
/// próxima vez que cambien sus líneas o descuentos.
/// </summary>
public sealed class UpdateDiscount(
    IDiscountRepository discounts,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<DiscountDetails>> ExecuteAsync(
        long id,
        string name,
        DiscountType discountType,
        decimal value,
        DateOnly? startDate,
        DateOnly? endDate,
        bool isActive,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<DiscountDetails>(
            async token =>
            {
                var discount = await discounts.FindAsync(id, token);

                if (discount is null)
                {
                    return SalesErrors.DiscountNotFound;
                }

                if (discount.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return SalesErrors.DiscountModified;
                }

                var oldValues = SaleAudit.Values(discount);
                var changed = discount.Update(
                    name, discountType, value, startDate, endDate, isActive, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return DiscountDetails.From(discount);
                }

                audit.Write(SaleAudit.OnDiscount(id) with
                {
                    OldValues = oldValues,
                    NewValues = SaleAudit.Values(discount),
                });

                // La respuesta necesita la versión nueva.
                await discounts.SaveAsync(discount, token);

                return DiscountDetails.From(discount);
            },
            cancellationToken);
}
