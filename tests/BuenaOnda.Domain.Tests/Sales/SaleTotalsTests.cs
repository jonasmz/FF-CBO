using BuenaOnda.Domain.Catalog;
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
}
