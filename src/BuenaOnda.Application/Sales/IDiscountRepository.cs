using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

public interface IDiscountRepository
{
    /// <summary>Descuentos ordenados por nombre.</summary>
    Task<Page<Discount>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    Task<Discount?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el descuento de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(Discount discount, CancellationToken cancellationToken = default);

    /// <summary>Guarda de inmediato los cambios, dentro de la transacción en curso.</summary>
    Task SaveAsync(Discount discount, CancellationToken cancellationToken = default);
}
