using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Suma con signo de los asientos de una sesión, por tipo.
/// </summary>
/// <param name="Sales">Ventas completadas en la sesión.</param>
/// <param name="ProductVoids">Anulaciones; negativo o cero.</param>
/// <param name="Courtesies">Cortesías; negativo o cero.</param>
/// <param name="Refunds">Reintegros; negativo o cero.</param>
/// <param name="CashIn">Ingresos manuales.</param>
/// <param name="CashOut">Egresos manuales; negativo o cero.</param>
public sealed record CashEntryTotals(
    Money Sales,
    Money ProductVoids,
    Money Courtesies,
    Money Refunds,
    Money CashIn,
    Money CashOut)
{
    /// <summary>
    /// Resultado de ventas: lo vendido menos anulaciones, cortesías y reintegros. No es el efectivo de la
    /// caja, que sale de los cobros y las devoluciones.
    /// </summary>
    public Money SalesResult =>
        Money.From(Sales.Amount + ProductVoids.Amount + Courtesies.Amount + Refunds.Amount);

    /// <summary>Ingresos más egresos manuales.</summary>
    public Money ManualNet => Money.From(CashIn.Amount + CashOut.Amount);
}
