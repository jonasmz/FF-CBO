using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

/// <summary>Total de las líneas de un combo y su descuento, con los que se prorratea (RN-10-15).</summary>
internal readonly record struct ComboShare(Money Lines, Money Discount);

/// <summary>
/// Cantidad y total de una línea, tal como cuentan para sus ajustes; <paramref name="Combo"/> es nulo si la
/// línea es suelta.
/// </summary>
internal readonly record struct AdjustableLine(long ItemId, decimal Quantity, Money Total, ComboShare? Combo = null);

/// <summary>
/// Acumulado de ajustes frente a unas líneas y totales, con el que se calcula el importe de cada ajuste de
/// línea (RN-09-10). Una línea de combo descuenta la parte proporcional del descuento de su combo (RN-10-15);
/// las sueltas, la de los descuentos generales (RN-10-16).
/// </summary>
internal sealed class AdjustmentTally
{
    private readonly Money _total;
    private readonly IReadOnlyList<AdjustableLine> _lines;
    private readonly decimal _looseSubtotal;
    private readonly decimal _looseTotal;
    private readonly Dictionary<long, (decimal Quantity, decimal Amount)> _byLine = [];
    private decimal _amount;

    public AdjustmentTally(Money subtotal, Money total, IReadOnlyList<AdjustableLine> lines)
    {
        _total = total;
        _lines = lines;

        // Lo que no es de un combo queda para las líneas sueltas y los descuentos generales.
        var comboLines = lines.Where(line => line.Combo is not null).ToList();
        _looseSubtotal = subtotal.Amount - comboLines.Sum(line => line.Total.Amount);
        _looseTotal = total.Amount - comboLines.Sum(line => Net(line.Total.Amount, line));
    }

    /// <summary>Parte del total que queda sin ajustar.</summary>
    public decimal Remaining => _total.Amount - _amount;

    /// <summary>Si la línea tiene esa cantidad sin ajustar (RN-09-09).</summary>
    public bool Fits(long itemId, decimal quantity) =>
        _byLine.GetValueOrDefault(itemId).Quantity + quantity <= Line(itemId).Quantity;

    /// <summary>Precio unitario de la línea descontando su parte de los descuentos.</summary>
    public Money NetUnitPrice(long itemId, Money unitPrice) => Money.From(Net(unitPrice.Amount, Line(itemId)));

    /// <summary>
    /// Parte del total de la línea que corresponde a esa cantidad, descontando la parte proporcional de los
    /// descuentos. El ajuste que completa la línea toma el resto exacto, para que sus ajustes sumen el neto de
    /// la línea.
    /// </summary>
    public Money LineAmount(long itemId, decimal quantity)
    {
        var line = Line(itemId);
        var adjusted = _byLine.GetValueOrDefault(itemId);

        var amount = adjusted.Quantity + quantity >= line.Quantity
            ? Money.From(Net(line.Total.Amount, line)).Amount - adjusted.Amount
            : Money.From(Net(line.Total.Amount * quantity / line.Quantity, line)).Amount;

        // Los netos de las líneas, redondeados por separado, pueden superar el total por unos centavos.
        var excess = amount - Remaining;

        if (excess > 0m && excess <= 0.01m * _lines.Count)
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

    /// <summary>
    /// Un importe de la línea sin redondear, descontada su parte de los descuentos. Un total 0 solo tiene
    /// líneas sin importe. El orden de las operaciones evita desbordar.
    /// </summary>
    private decimal Net(decimal amount, AdjustableLine line)
    {
        var (net, gross) = line.Combo is { } combo
            ? (combo.Lines.Amount - combo.Discount.Amount, combo.Lines.Amount)
            : (_looseTotal, _looseSubtotal);

        return gross == 0m ? 0m : amount * net / gross;
    }

    private AdjustableLine Line(long itemId) => _lines.First(line => line.ItemId == itemId);
}
