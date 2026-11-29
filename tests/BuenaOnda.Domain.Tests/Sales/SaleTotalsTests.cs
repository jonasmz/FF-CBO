using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Domain.Tests.Sales;

public class SaleTotalsTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Total_adds_the_line_totals_rounded_to_cents()
    {
        var category = Category.Create("Comidas", null, Now).Value;
        var fries = MenuItem.Create(category, null, "Papas", null, 0.25m, Now).Value;
        var sale = Sale.Open(SaleType.Direct, null, null, null, new UserId(1), Now).Value;

        // 0,5 × 0,25 = 0,125 en cada línea: se redondea cada una antes de sumar.
        sale.AddItem(fries, category, 0.5m, null, Now);
        sale.AddItem(fries, category, 0.5m, null, Now);

        Assert.Equal([0.13m, 0.13m], sale.Items.Select(item => item.LineTotalAmount.Amount));
        Assert.Equal(0.26m, sale.SubtotalAmount.Amount);
        Assert.Equal(0.26m, sale.TotalAmount.Amount);
    }

    [Fact]
    public void Each_discount_is_calculated_over_the_subtotal_and_recalculated_with_the_lines()
    {
        var category = Category.Create("Comidas", null, Now).Value;
        var burger = MenuItem.Create(category, null, "Hamburguesa", null, 10.05m, Now).Value;
        var sale = Sale.Open(SaleType.Direct, null, null, null, new UserId(1), Now).Value;
        sale.AddItem(burger, category, 1m, null, Now);

        var half = Discount.Create("Mitad", DiscountType.Percentage, 50m, null, null, Now).Value;
        var five = Discount.Create("Cinco", DiscountType.FixedAmount, 5.03m, null, null, Now).Value;
        SetId(half, 1);
        SetId(five, 2);
        var today = new DateOnly(2026, 1, 1);

        // 5,025 se redondea a 5,03: junto con 5,03 supera el subtotal y no se admite.
        Assert.True(sale.ApplyDiscount(half, today, Now).IsSuccess);
        Assert.Equal(
            SalesErrors.DiscountsExceedSubtotal, sale.ApplyDiscount(five, today, Now).Error);
        Assert.Equal(5.02m, sale.TotalAmount.Amount);

        sale.AddItem(burger, category, 1m, null, Now);
        Assert.True(sale.ApplyDiscount(five, today, Now).IsSuccess);

        Assert.Equal(20.10m, sale.SubtotalAmount.Amount);
        Assert.Equal(15.08m, sale.DiscountAmount.Amount);
        Assert.Equal(5.02m, sale.TotalAmount.Amount);
    }

    [Fact]
    public void Payments_cannot_exceed_the_balance_nor_the_total_drop_below_them()
    {
        var user = new UserId(1);
        var category = Category.Create("Comidas", null, Now).Value;
        var burger = MenuItem.Create(category, null, "Hamburguesa", null, 10m, Now).Value;
        var cash = PaymentMethod.Create("CASH", "Efectivo", affectsCashBalance: true, Now).Value;
        var session = CashRegisterSession.Open(0m, user, Now).Value;
        var flow = new CashFlow(Money.From(0m), Money.From(0m), Money.From(0m));
        var sale = Sale.Open(SaleType.Direct, null, null, null, user, Now).Value;
        var item = sale.AddItem(burger, category, 2m, null, Now).Value;

        Assert.True(sale.RecordPayment(cash, session, flow, 15m, null, user, Now).IsSuccess);
        Assert.Equal(
            SalesErrors.PaymentExceedsBalance,
            sale.RecordPayment(cash, session, flow, 5.01m, null, user, Now).Error);

        Assert.Equal(SalesErrors.BelowPaid, sale.ChangeItem(item.Id, 1m, null, Now).Error);
        Assert.Equal(15m, sale.PaidAmount.Amount);
        Assert.Equal(5m, sale.BalanceAmount.Amount);
    }

    private static void SetId(Discount discount, long id) =>
        typeof(Discount).BaseType!.GetProperty(nameof(Discount.Id))!.SetValue(discount, id);
}
