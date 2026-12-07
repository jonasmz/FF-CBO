namespace BuenaOnda.Application.Reports;

public interface ICashReportQuery
{
    /// <summary>Sesiones cerradas (<c>closed_at</c>) en [from, to), de la más antigua a la más reciente.</summary>
    Task<IReadOnlyList<CashSessionReportRow>> GetClosedSessionsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);

    /// <summary>Movimientos manuales de las sesiones cerradas en [from, to), por usuario.</summary>
    Task<IReadOnlyList<CashMovementsByUser>> GetManualMovementsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);
}
