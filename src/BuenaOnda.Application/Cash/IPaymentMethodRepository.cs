using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

public interface IPaymentMethodRepository
{
    /// <summary>Medios de pago ordenados por nombre.</summary>
    Task<Page<PaymentMethod>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    Task<PaymentMethod?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Como <see cref="FindAsync"/>, para cambiarlo: hasta que termine la transacción en curso ninguna otra
    /// puede modificarlo ni usarlo en una operación.
    /// </summary>
    Task<PaymentMethod?> LockAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Como <see cref="FindAsync"/>, para usarlo en una operación: hasta que termine la transacción en curso
    /// ninguna otra puede modificarlo.
    /// </summary>
    Task<PaymentMethod?> FindForUseAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Si ya se usó en alguna operación.</summary>
    Task<bool> IsUsedAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Si otro medio, distinto de <paramref name="exceptId"/>, ya usa el código.</summary>
    Task<bool> IsCodeTakenAsync(string code, long? exceptId = null, CancellationToken cancellationToken = default);

    /// <summary>Si otro medio, distinto de <paramref name="exceptId"/>, ya usa el nombre.</summary>
    Task<bool> IsNameTakenAsync(string name, long? exceptId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el medio de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(PaymentMethod method, CancellationToken cancellationToken = default);
}
