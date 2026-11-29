using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Domain.Tests.Sales;

public class SaleAdjustmentLimitsTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_line_adjustment_is_prorated_and_limited_to_the_sold_quantity()
    {
        var user = new UserId(1);
        var category = Category.Create("Comidas", null, Now).Value;
        var burger = MenuItem.Create(category, null, "Hamburguesa", null, 10m, Now).Value;
        var sale = Sale.Open(SaleType.Direct, null, null, null, user, Now).Value;
        var item = sale.AddItem(burger, category, 3m, null, Now).Value;
        var five = Discount.Create("Cinco", DiscountType.FixedAmount, 5m, null, null, Now).Value;
        sale.ApplyDiscount(five, new DateOnly(2026, 1, 1), Now);

        Assert.Equal(
            AdjustmentErrors.ExceedsLineQuantity,
            sale.RequestAdjustment(
                AdjustmentType.ProductVoid, item.Id, 3.001m, false, "Error", user, Now).Error);

        // 10 de 30, descontada su parte de los 5: 10 × 25 / 30.
        var voided = sale.RequestAdjustment(
            AdjustmentType.ProductVoid, item.Id, 1m, false, "Error", user, Now).Value;

        Assert.Equal(8.33m, voided.Amount.Amount);
        // Una solicitud pendiente no reduce el saldo.
        Assert.Equal(25m, sale.BalanceAmount.Amount);
    }
}
