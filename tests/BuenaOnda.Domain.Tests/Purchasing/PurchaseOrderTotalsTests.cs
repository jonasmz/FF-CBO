using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Domain.Tests.Purchasing;

public class PurchaseOrderTotalsTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Total_adds_the_line_totals_rounded_to_cents()
    {
        var supplier = Supplier.Create("Proveedor", null, null, null, null, Now).Value;
        var meat = Ingredient.Create("Carne", "g", 10m, Now).Value;

        // 1,5 × 0,3333 = 0,49995 y 0,5 × 0,25 = 0,125: cada línea se redondea antes de sumar.
        var order = PurchaseOrder.Create(
            supplier,
            null,
            new DateOnly(2026, 1, 1),
            null,
            [new PurchaseLine(meat, 1.5m, 0.3333m), new PurchaseLine(meat, 0.5m, 0.25m)],
            new UserId(1),
            Now).Value;

        Assert.Equal([0.50m, 0.13m], order.Items.Select(item => item.LineTotalAmount.Amount));
        Assert.Equal(0.63m, order.TotalAmount.Amount);
    }
}
