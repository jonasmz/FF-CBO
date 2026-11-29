using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Da de alta un descuento.
/// </summary>
public sealed class CreateDiscount(
    IDiscountRepository discounts,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<DiscountDetails>> ExecuteAsync(
        string name,
        DiscountType discountType,
        decimal value,
        DateOnly? startDate,
        DateOnly? endDate,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<DiscountDetails>(
            async token =>
            {
                var created = Discount.Create(
                    name, discountType, value, startDate, endDate, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created.Error;
                }

                var discount = created.Value;

                await discounts.AddAsync(discount, token);
                audit.Write(SaleAudit.OnDiscount(discount.Id) with
                {
                    NewValues = SaleAudit.Values(discount),
                });

                return DiscountDetails.From(discount);
            },
            cancellationToken);
}
