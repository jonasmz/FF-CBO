using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;

namespace BuenaOnda.Application.Catalog;

public interface IMenuItemRepository
{
    /// <summary>Productos que cumplen el filtro, ordenados por nombre.</summary>
    Task<Page<MenuItemListing>> ListAsync(
        MenuItemFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<MenuItemListing?> FindListingAsync(long id, CancellationToken cancellationToken = default);

    Task<MenuItem?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Si otro producto, distinto de <paramref name="exceptId"/>, ya usa el SKU.</summary>
    Task<bool> IsSkuTakenAsync(string sku, long? exceptId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el producto de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(MenuItem item, CancellationToken cancellationToken = default);
}
