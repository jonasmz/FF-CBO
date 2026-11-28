using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;

namespace BuenaOnda.Application.Catalog;

public interface IDiningTableRepository
{
    /// <summary>Mesas ordenadas por número.</summary>
    Task<Page<DiningTable>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    Task<DiningTable?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Si otra mesa, distinta de <paramref name="exceptId"/>, ya usa el número.</summary>
    Task<bool> IsNumberTakenAsync(
        int tableNumber,
        long? exceptId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda la mesa de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(DiningTable table, CancellationToken cancellationToken = default);
}
