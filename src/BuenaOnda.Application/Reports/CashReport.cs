namespace BuenaOnda.Application.Reports;

/// <summary>Caja del período: sesiones cerradas en él y movimientos manuales de esas sesiones (RN-11-16).</summary>
public sealed record CashReport(
    DateOnly From,
    DateOnly To,
    int SessionCount,
    decimal ShortageAmount,
    decimal SurplusAmount,
    decimal NetDifferenceAmount,
    IReadOnlyList<CashSessionReportRow> Sessions,
    IReadOnlyList<CashMovementsByUser> ManualMovements,
    string? FromTime = null,
    string? ToTime = null);

/// <summary>Una sesión cerrada. <c>DifferenceAmount</c> es contado menos esperado: negativo es faltante.</summary>
public sealed record CashSessionReportRow(
    long Id,
    DateTimeOffset OpenedAt,
    DateTimeOffset ClosedAt,
    string OpenedByUserName,
    string ClosedByUserName,
    decimal OpeningAmount,
    decimal ExpectedClosingAmount,
    decimal CountedClosingAmount,
    decimal DifferenceAmount);

/// <summary>Entradas y salidas manuales de un usuario; la salida va como importe positivo.</summary>
public sealed record CashMovementsByUser(
    long UserId,
    string UserName,
    int CashInCount,
    decimal CashInAmount,
    int CashOutCount,
    decimal CashOutAmount);
