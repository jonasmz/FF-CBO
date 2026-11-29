using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

public interface ISupplierRepository
{
    /// <summary>Proveedores ordenados por nombre.</summary>
    Task<Page<Supplier>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    Task<Supplier?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el proveedor de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default);
}
