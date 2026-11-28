using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;

namespace BuenaOnda.Application.Catalog;

public interface ICategoryRepository
{
    /// <summary>Categorías ordenadas por nombre.</summary>
    Task<Page<Category>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    Task<Category?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Si otra categoría, distinta de <paramref name="exceptId"/>, ya usa el nombre, sin distinguir
    /// mayúsculas.
    /// </summary>
    Task<bool> IsNameTakenAsync(string name, long? exceptId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda la categoría de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(Category category, CancellationToken cancellationToken = default);
}
