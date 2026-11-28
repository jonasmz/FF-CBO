using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

public interface IIngredientRepository
{
    /// <summary>Ingredientes ordenados por nombre.</summary>
    Task<Page<Ingredient>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    Task<Ingredient?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Si otro ingrediente, distinto de <paramref name="exceptId"/>, ya usa el nombre, sin distinguir
    /// mayúsculas.
    /// </summary>
    Task<bool> IsNameTakenAsync(string name, long? exceptId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el ingrediente de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(Ingredient ingredient, CancellationToken cancellationToken = default);
}
