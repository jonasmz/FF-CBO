using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

/// <summary>Cantidad y total de una línea, tal como cuentan para sus ajustes.</summary>
internal readonly record struct AdjustableLine(long ItemId, decimal Quantity, Money Total);

/// <summary>
/// Acumulado de ajustes frente a unas líneas y totales, con el que se calcula el importe de cada ajuste de
/// línea (RN-09-10).
/// </summary>
internal sealed class AdjustmentTally(Money subtotal, Money total, IReadOnlyList<AdjustableLine> lines)
{
    private readonly Dictionary<long, (decimal Quantity, decimal Amount)> _byLine = [];
    private decimal _amount;

    /// <summary>Parte del total que queda sin ajustar.</summary>
    public decimal Remaining => total.Amount - _amount;

    /// <summary>Si la línea tiene esa cantidad sin ajustar (RN-09-09).</summary>
    public bool Fits(long itemId, decimal quantity) =>
        _byLine.GetValueOrDefault(itemId).Quantity + quantity <= Line(itemId).Quantity;

    /// <summary>
    /// Parte del total de la línea que corresponde a esa cantidad, descontando la parte proporcional de los
    /// descuentos. El ajuste que completa la línea toma el resto exacto, para que sus ajustes sumen el neto de
    /// la línea.
    /// </summary>
    public Money LineAmount(long itemId, decimal quantity)
    {
        // Un subtotal 0 solo tiene líneas sin importe.
        if (subtotal.Amount == 0m)
        {
            return Money.From(0m);
        }

        var line = Line(itemId);
        var adjusted = _byLine.GetValueOrDefault(itemId);

        // El orden de las operaciones evita desbordar.
        var amount = adjusted.Quantity + quantity >= line.Quantity
            ? Money.From(line.Total.Amount * total.Amount / subtotal.Amount).Amount - adjusted.Amount
            : Money.From(
                line.Total.Amount * quantity / line.Quantity * total.Amount / subtotal.Amount).Amount;

        // Los netos de las líneas, redondeados por separado, pueden superar el total por unos centavos.
        var excess = amount - Remaining;

        if (excess > 0m && excess <= 0.01m * lines.Count)
        {
            amount = Remaining;
        }

        return Money.From(Math.Max(amount, 0m));
    }

    /// <summary>Suma un ajuste al acumulado.</summary>
    public void Add(long? itemId, decimal? quantity, Money amount)
    {
        _amount += amount.Amount;

        if (itemId is { } id)
        {
            var adjusted = _byLine.GetValueOrDefault(id);
            _byLine[id] = (adjusted.Quantity + quantity!.Value, adjusted.Amount + amount.Amount);
        }
    }

    private AdjustableLine Line(long itemId) => lines.First(line => line.ItemId == itemId);
}
