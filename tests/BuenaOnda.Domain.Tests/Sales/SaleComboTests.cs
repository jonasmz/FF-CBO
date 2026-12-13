using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Domain.Tests.Sales;

public class SaleComboTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly Category _category = Category.Create("Comidas", null, Now).Value;
    private readonly MenuItem _burger;
    private readonly MenuItem _fries;

    public SaleComboTests()
    {
        _burger = MenuItem.Create(_category, null, "Hamburguesa", null, 10.05m, Now).Value;
        _fries = MenuItem.Create(_category, null, "Papas", null, 3.30m, Now).Value;
        SetId(_burger, 1);
        SetId(_fries, 2);
    }

    [Fact]
    public void A_percentage_is_taken_over_the_combo_lines_and_rounded()
    {
        var sale = NewSale();
        var combo = NewCombo(DiscountType.Percentage, 15m);

        var added = Add(sale, combo, 2).Value;

        // Dos combos: líneas al doble, 20,10 + 6,60 = 26,70; el 15 % es 4,005 y se redondea a 4,01.
        Assert.Equal([2m, 2m], sale.ItemsOf(added).Select(item => item.Quantity));
        Assert.Equal(4.01m, added.DiscountAmount.Amount);
        Assert.Equal(26.70m, sale.SubtotalAmount.Amount);
        Assert.Equal(4.01m, sale.DiscountAmount.Amount);
        Assert.Equal(22.69m, sale.TotalAmount.Amount);

        // 40,05 × 15 % = 6,0075.
        Assert.True(sale.ChangeCombo(added.Id, 3, Now).Value);
        Assert.Equal([3m, 3m], sale.ItemsOf(added).Select(item => item.Quantity));
        Assert.Equal(6.01m, sale.DiscountAmount.Amount);
        Assert.Equal(34.04m, sale.TotalAmount.Amount);
    }

    [Fact]
    public void A_fixed_amount_is_multiplied_by_the_combos_and_excludes_general_discounts()
    {
        var sale = NewSale();
        var combo = NewCombo(DiscountType.FixedAmount, 2.50m);
        var added = Add(sale, combo, 2).Value;
        var discount = Discount.Create("Cinco", DiscountType.FixedAmount, 5m, null, null, Now).Value;

        Assert.Equal(5m, added.DiscountAmount.Amount);
        Assert.Equal(21.70m, sale.TotalAmount.Amount);
        Assert.Equal(
            SalesErrors.ItemInCombo,
            sale.ChangeItem(sale.Items[0].Id, 1m, null, Now).Error);
        Assert.Equal(
            SalesErrors.ComboWithDiscounts,
            sale.ApplyDiscount(discount, new DateOnly(2026, 1, 1), Now).Error);

        Assert.True(sale.RemoveCombo(added.Id, Now).IsSuccess);
        Assert.Empty(sale.Items);
        Assert.Equal(0m, sale.TotalAmount.Amount);

        sale.AddItem(_burger, _category, 1m, null, Now);
        sale.ApplyDiscount(discount, new DateOnly(2026, 1, 1), Now);
        Assert.Equal(SalesErrors.ComboWithDiscounts, Add(sale, combo, 1).Error);
    }

    [Fact]
    public void A_combo_line_is_prorated_with_its_combo_discount_and_a_loose_line_at_list_price()
    {
        var user = new UserId(1);
        var sale = NewSale();
        sale.AddItem(_fries, _category, 1m, null, Now);
        var added = Add(sale, NewCombo(DiscountType.Percentage, 15m), 2).Value;
        var loose = sale.Items.Single(item => item.SaleCombo is null);
        var burger = sale.ItemsOf(added).Single(item => item.MenuItemId == _burger.Id);

        // Una de dos hamburguesas: 10,05 × (26,70 − 4,01) / 26,70 = 8,5405…
        var voided = sale.RequestAdjustment(
            AdjustmentType.ProductVoid, burger.Id, 1m, false, "Error", user, Now).Value;
        Assert.Equal(8.54m, voided.Amount.Amount);

        // La línea suelta no comparte el descuento del combo.
        var free = sale.RequestAdjustment(
            AdjustmentType.ProductVoid, loose.Id, 1m, false, "Error", user, Now).Value;
        Assert.Equal(3.30m, free.Amount.Amount);
    }

    private static Sale NewSale() => Sale.Open(SaleType.Direct, null, null, null, new UserId(1), Now).Value;

    private Combo NewCombo(DiscountType discountType, decimal value)
    {
        var combo = Combo.Create(
            "Combo", null, discountType, value, [new(_burger, 1m), new(_fries, 1m)], Now).Value;
        SetId(combo, 1);
        return combo;
    }

    private Result<SaleCombo> Add(Sale sale, Combo combo, int quantity)
    {
        var added = sale.AddCombo(combo, [_burger, _fries], [_category], quantity, Now);

        // La persistencia asigna los identificadores al guardar.
        if (added.IsSuccess)
        {
            SetId(added.Value, 1);
            var id = 0L;

            foreach (var item in sale.Items)
            {
                SetId(item, ++id);
            }
        }

        return added;
    }

    private static void SetId<T>(T entity, long id)
        where T : Entity<long> =>
        typeof(Entity<long>).GetProperty(nameof(Entity<long>.Id))!.SetValue(entity, id);
}
