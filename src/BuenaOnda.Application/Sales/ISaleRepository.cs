using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

public interface ISaleRepository
{
    /// <summary>
    /// Ventas que cumplen el filtro, de la abierta más recientemente a la más antigua, solo con sus cobros y ajustes confirmados.
    /// </summary>
    Task<Page<Sale>> ListAsync(
        SaleFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Venta con sus líneas, descuentos, cobros y ajustes; sin sus reintegros, que solo trae
    /// <see cref="LockAsync"/>.
    /// </summary>
    Task<Sale?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Como <see cref="FindAsync"/>, más sus reintegros; además, hasta que termine la transacción en curso
    /// ninguna otra puede bloquearla ni modificarla. Requiere una transacción.
    /// </summary>
    Task<Sale?> LockAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Si la mesa tiene una venta abierta (RN-08-02).</summary>
    Task<bool> IsTableOccupiedAsync(long tableId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mesas activas, y las inactivas que aún tienen una venta abierta, ordenadas por número.
    /// </summary>
    Task<Page<TableOccupancy>> ListTableOccupancyAsync(
        PageRequest page,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda la venta de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(Sale sale, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda de inmediato los cambios de la venta, dentro de la transacción en curso, para asignar los
    /// identificadores de sus líneas nuevas.
    /// </summary>
    Task SaveAsync(Sale sale, CancellationToken cancellationToken = default);
}
