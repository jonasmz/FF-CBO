using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Domain.Tests.Sales;

public class SaleRefundLimitsTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly UserId User = new(1);

    [Fact]
    public void Successive_refunds_stay_within_what_was_collected_and_consumed()
    {
        var category = Category.Create("Comidas", null, Now).Value;
        var product = MenuItem.Create(category, null, "Hamburguesa", null, 10m, Now).Value;
        var bread = Ingredient.Create("Pan", "u", 100m, Now).Value;
        SetId(bread, 1);
        var recipe = Recipe.Create(product.Id, [new RecipeLine(bread, 0.3333m)], Now).Value;
        var cash = PaymentMethod.Create("CASH", "Efectivo", affectsCashBalance: true, Now).Value;
        var session = CashRegisterSession.Open(0m, User, Now).Value;
        var sale = Sale.Open(SaleType.Direct, null, null, null, User, Now).Value;
        var item = sale.AddItem(product, category, 3m, null, Now).Value;
        sale.RecordPayment(cash, session, Flow(0m, 0m), 25m, null, User, Now);
        var movements = sale.Complete(session, [recipe], [bread], User, null, Now).Value.StockMovements.ToList();

        // Pendientes: no reservan; el límite se comprueba de nuevo al confirmar.
        var first = Request(sale, 1, item.Id, 2m);
        var second = Request(sale, 2, item.Id, 1m);
        Assert.Equal(
            RefundErrors.ExceedsUnitAmount,
            sale.RequestRefund([new RefundLine(item.Id, 1m, 10.01m, false)], "Prueba", User, Now).Error);

        Assert.Equal(
            RefundErrors.InsufficientCash,
            Confirm(first, 20m, Flow(25m, 10m)).Error);
        var confirmed = Confirm(first, 20m, Flow(25m, 0m)).Value;

        Assert.Equal(CashEntryType.Refund, confirmed.CashEntry.EntryType);
        Assert.Equal(-20m, confirmed.CashEntry.Amount.Amount);
        movements.AddRange(confirmed.StockMovements);
        // Se cobraron 25: ya solo quedan 5 por devolver.
        Assert.Equal(RefundErrors.ExceedsCollected, Confirm(second, 10m, Flow(25m, 20m)).Error);
        var third = sale.RequestRefund(
            [new RefundLine(item.Id, 1m, 5m, true)], "Prueba", User, Now).Value;
        SetId(third, 3);
        var last = Confirm(third, 5m, Flow(25m, 20m)).Value;
        movements.AddRange(last.StockMovements);

        var consumed = -movements.Where(m => m.MovementType == StockMovementType.Sale).Sum(m => m.QuantityDelta.Value);
        var returned = movements.Where(m => m.MovementType == StockMovementType.Return).Sum(m => m.QuantityDelta.Value);
        Assert.Equal(0.9999m, consumed);
        Assert.Equal(0.9999m, returned);
        Assert.Equal(
            RefundErrors.ExceedsLineQuantity,
            sale.RequestRefund([new RefundLine(item.Id, 1m, 1m, false)], "Prueba", User, Now).Error);
        // Un reintegro no reabre el saldo, y lo reintegrado tampoco se puede anular.
        Assert.Equal(5m, sale.BalanceAmount.Amount);
        Assert.Equal(
            AdjustmentErrors.ExceedsLineQuantity,
            sale.RequestAdjustment(AdjustmentType.ProductVoid, item.Id, 1m, false, "Prueba", User, Now).Error);

        Result<RefundConfirmation> Confirm(Refund refund, decimal amount, CashFlow flow) =>
            sale.ConfirmRefund(
                refund.Id,
                [new RefundPaymentLine(cash, amount, null)],
                session,
                flow,
                new Dictionary<long, IReadOnlyList<StockMovement>> { [item.Id] = movements.ToList() },
                User,
                null,
                Now);
    }

    private static Refund Request(Sale sale, long id, long itemId, decimal quantity)
    {
        var refund = sale.RequestRefund(
            [new RefundLine(itemId, quantity, 10m, true)], "Prueba", User, Now).Value;
        // El identificador lo asigna la persistencia; aquí se fija a mano.
        SetId(refund, id);
        return refund;
    }

    private static CashFlow Flow(decimal payments, decimal refunds) =>
        new(Money.From(payments), Money.From(refunds), Money.From(0m));

    private static void SetId<T>(T entity, long id)
        where T : Entity<long> =>
        typeof(Entity<long>).GetProperty(nameof(Entity<long>.Id))!.SetValue(entity, id);
}
