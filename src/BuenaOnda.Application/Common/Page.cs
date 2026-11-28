namespace BuenaOnda.Application.Common;

/// <summary>
/// Página de un listado.
/// </summary>
/// <param name="Items">Elementos de la página.</param>
/// <param name="Total">Cantidad de elementos del listado completo.</param>
public sealed record Page<T>(IReadOnlyList<T> Items, int Total);
