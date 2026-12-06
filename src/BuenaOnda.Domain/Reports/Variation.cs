namespace BuenaOnda.Domain.Reports;

/// <summary>Cambio de un indicador entre el período actual y el anterior.</summary>
public readonly record struct Variation(decimal Current, decimal Previous)
{
    public decimal Delta => Current - Previous;

    /// <summary>Variación porcentual con un decimal; <c>null</c> si el valor previo es 0.</summary>
    public decimal? DeltaPercent => Previous == 0
        ? null
        : Math.Round(Delta / Math.Abs(Previous) * 100, 1, MidpointRounding.AwayFromZero);
}
