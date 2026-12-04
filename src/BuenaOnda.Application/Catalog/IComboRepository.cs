using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;

namespace BuenaOnda.Application.Catalog;

public interface IComboRepository
{
    /// <summary>Combos ordenados por nombre; con <paramref name="offeredOnly"/>, solo los que se ofrecen.</summary>
    Task<Page<ComboListing>> ListAsync(
        bool offeredOnly,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<ComboListing?> FindListingAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Combo con sus productos, para modificarlo.</summary>
    Task<Combo?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el combo de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(Combo combo, CancellationToken cancellationToken = default);

    /// <summary>Guarda de inmediato los cambios, dentro de la transacción en curso.</summary>
    Task SaveAsync(Combo combo, CancellationToken cancellationToken = default);
}
