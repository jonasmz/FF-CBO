using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Common;

/// <summary>
/// Página pedida en un listado. Solo se puede crear con valores válidos.
/// </summary>
public sealed record PageRequest
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private PageRequest(int page, int pageSize)
    {
        Page = page;
        PageSize = pageSize;
    }

    public int Page { get; }

    public int PageSize { get; }

    /// <summary>Elementos anteriores a la página pedida.</summary>
    public int Skip => (Page - 1) * PageSize;

    /// <summary>Página única y grande para exportar; no pasa por el tope de los listados.</summary>
    internal static PageRequest ForExport(int size) => new(1, size);

    public static Result<PageRequest> Create(int? page = null, int? pageSize = null)
    {
        var number = page ?? DefaultPage;
        var size = pageSize ?? DefaultPageSize;

        if (size is < 1 or > MaxPageSize)
        {
            return DomainError.Validation(
                "common.invalid_page_size",
                $"El tamaño de página debe estar entre 1 y {MaxPageSize}.");
        }

        // El límite superior evita que el cálculo de elementos a saltar desborde.
        if (number < 1 || (long)(number - 1) * size > int.MaxValue)
        {
            return DomainError.Validation(
                "common.invalid_page",
                "El número de página está fuera de rango; la primera es la 1.");
        }

        return new PageRequest(number, size);
    }
}
