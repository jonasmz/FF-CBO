using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Condiciones de una consulta de ventas. Se cumplen todas las indicadas.
/// </summary>
public sealed record SaleFilter
{
    public SaleStatus? Status { get; init; }

    public long? TableId { get; init; }

    public long? EmployeeId { get; init; }

    /// <summary>
    /// Solo completadas con saldo pendiente: total menos ajustes confirmados y cobros mayor que cero.
    /// Con <see cref="Status"/> distinto de completada no devuelve nada.
    /// </summary>
    public bool WithDebt { get; init; }

    /// <summary>Solo ventas con alguna cortesía confirmada, de una línea o de toda la venta.</summary>
    public bool WithCourtesy { get; init; }

    /// <summary>Abiertas desde este instante, incluido.</summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>Abiertas antes de este instante.</summary>
    public DateTimeOffset? To { get; init; }
}
