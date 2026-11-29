using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Domain.Tests.Sales;

public class SaleAdjustmentEffectsTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 1, 1);
    private static readonly UserId User = new(1);

    private readonly Category _category = Category.Create("Comidas", null, Now).Value;
    private readonly Sale _sale = Sale.Open(SaleType.Direct, null, null, null, User, Now).Value;
    private long _nextAdjustmentId;

    [Fact]
    public void Restocked_units_are_not_consumed_or_are_returned_from_the_original_consumption()
    {
        var bread = Ingredient.Create("Pan", "u", 100m, Now).Value;
        SetId(bread, 1);
        var burger = Product();
        var recipe = Recipe.Create(burger.Id, [new RecipeLine(bread, 0.5m)], Now).Value;
        var session = CashRegisterSession.Open(0m, User, Now).Value;
        var item = _sale.AddItem(burger, _category, 4m, null, Now).Value;

        Confirm(Request(AdjustmentType.ProductVoid, item.Id, 1m, restock: true), null, [], Now);
        var completion = _sale.Complete(session, [recipe], [bread], User, null, Now.AddMinutes(1)).Value;

        // Quedan 3 unidades: 1,5 de consumo.
        var consumption = Assert.Single(completion.StockMovements);
        Assert.Equal(-1.5m, consumption.QuantityDelta.Value);
        Assert.Equal(40m, completion.CashEntry.Amount.Amount);
        Assert.Equal(-10m, Assert.Single(completion.AdjustmentEntries).Amount.Amount);

        var confirmation = Confirm(
            Request(AdjustmentType.ProductVoid, item.Id, 1m, restock: true),
            session,
            completion.StockMovements,
            Now.AddMinutes(2));

        // 1,5 × 1 / 3.
        var returned = Assert.Single(confirmation.StockMovements);
        Assert.Equal(0.5m, returned.QuantityDelta.Value);
        Assert.Equal(CashEntryType.ProductVoid, confirmation.CashEntry!.EntryType);
        Assert.Equal(-10m, confirmation.CashEntry.Amount.Amount);
        Assert.Equal(20m, _sale.BalanceAmount.Amount);
        // Lo devuelto más lo nuevo no supera lo consumido.
        Assert.Equal(
            1m, Assert.Single(StockReturn.For([consumption, returned], 3m, 3m)).Quantity.Value);
    }

    [Fact]
    public void Line_adjustments_add_up_to_the_net_of_the_line_and_follow_the_discounts()
    {
        var item = _sale.AddItem(Product(), _category, 3m, null, Now).Value;
        var ten = Discount.Create("Diez", DiscountType.FixedAmount, 10m, null, null, Now).Value;
        _sale.ApplyDiscount(ten, Today, Now);

        for (var unit = 0; unit < 3; unit++)
        {
            Confirm(Request(AdjustmentType.ProductVoid, item.Id, 1m), null, [], Now.AddMinutes(unit));
        }

        // El último toma el resto: tres veces 6,67 superaría el total.
        Assert.Equal([6.67m, 6.67m, 6.66m], Amounts());

        _sale.RemoveDiscount(ten.Id, Now);
        Assert.Equal([10m, 10m, 10m], Amounts());
        Assert.Equal(0m, _sale.BalanceAmount.Amount);
    }

    [Fact]
    public void A_sale_courtesy_follows_the_discounts_but_does_not_cover_new_lines()
    {
        var burger = Product();
        _sale.AddItem(burger, _category, 3m, null, Now);
        Confirm(Request(AdjustmentType.Courtesy, null, null), null, [], Now);
        var five = Discount.Create("Cinco", DiscountType.FixedAmount, 5m, null, null, Now).Value;

        _sale.ApplyDiscount(five, Today, Now);
        Assert.Equal([25m], Amounts());

        _sale.RemoveDiscount(five.Id, Now);
        Assert.Equal([30m], Amounts());

        _sale.AddItem(burger, _category, 1m, null, Now);
        Assert.Equal([30m], Amounts());
        Assert.Equal(10m, _sale.BalanceAmount.Amount);
    }

    private MenuItem Product() => MenuItem.Create(_category, null, "Hamburguesa", null, 10m, Now).Value;

    private IEnumerable<decimal> Amounts() => _sale.Adjustments.Select(adjustment => adjustment.Amount.Amount);

    private SaleAdjustment Request(AdjustmentType type, long? itemId, decimal? quantity, bool restock = false)
    {
        var adjustment = _sale.RequestAdjustment(type, itemId, quantity, restock, "Prueba", User, Now).Value;
        // El identificador lo asigna la persistencia; aquí se fija a mano.
        SetId(adjustment, ++_nextAdjustmentId);
        return adjustment;
    }

    private AdjustmentConfirmation Confirm(
        SaleAdjustment adjustment,
        CashRegisterSession? session,
        IReadOnlyCollection<StockMovement> lineMovements,
        DateTimeOffset now) =>
        _sale.ConfirmAdjustment(adjustment.Id, session, lineMovements, User, null, now).Value;

    private static void SetId<T>(T entity, long id)
        where T : Entity<long> =>
        typeof(Entity<long>).GetProperty(nameof(Entity<long>.Id))!.SetValue(entity, id);
}
