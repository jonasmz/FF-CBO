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

    /// <summary>Abiertas desde este instante, incluido.</summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>Abiertas antes de este instante.</summary>
    public DateTimeOffset? To { get; init; }
}
