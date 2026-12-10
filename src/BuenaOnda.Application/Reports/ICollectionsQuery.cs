namespace BuenaOnda.Application.Reports;

public interface ICollectionsQuery
{
    /// <summary>Cobros (<c>paid_at</c>) y devoluciones de dinero confirmadas en [from, to), por día y medio de pago.</summary>
    Task<IReadOnlyList<CollectionCell>> GetCollectionCellsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        string timeZone,
        CancellationToken cancellationToken = default);

    /// <summary>Ventas completadas con saldo positivo hoy, por días desde que se completaron y empleado.</summary>
    Task<IReadOnlyList<DebtCell>> GetOpenDebtAsync(
        DateOnly today,
        string timeZone,
        CancellationToken cancellationToken = default);

    /// <summary>Deuda generada y cobrada, y cobro y venta neta de las ventas completadas en [from, to).</summary>
    Task<PeriodDebtRaw> GetPeriodDebtAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);
}
