using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Administración de las cuentas de usuario.
/// </summary>
/// <remarks>
/// Las operaciones que modifican deben llamarse dentro de una transacción, sobre una cuenta obtenida con
/// <see cref="FindForUpdateAsync"/>.
/// </remarks>
public interface IUserAdministration
{
    Task<Page<UserAccount>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    Task<UserAccount?> FindAsync(UserId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Impide que otra transacción cambie quiénes son administradores hasta que termine la actual. Se
    /// pide antes de bloquear cuentas.
    /// </summary>
    Task LockAdministratorsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Como <see cref="FindAsync"/>, pero hasta que termine la transacción ninguna otra puede operar sobre
    /// la cuenta ni sus sesiones.
    /// </summary>
    Task<UserAccount?> FindForUpdateAsync(UserId id, CancellationToken cancellationToken = default);

    /// <summary>Si, aparte del indicado, hay un ADMIN activo que pueda iniciar sesión.</summary>
    Task<bool> HasOtherActiveAdminAsync(UserId id, CancellationToken cancellationToken = default);

    /// <summary>Si algún usuario está vinculado con el empleado.</summary>
    Task<bool> IsEmployeeLinkedAsync(long employeeId, CancellationToken cancellationToken = default);

    /// <summary>Vincula la cuenta con el empleado, o la desvincula si es <c>null</c>.</summary>
    Task<UserAccount> SetEmployeeAsync(
        UserId id,
        long? employeeId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una cuenta activa. Sin <paramref name="password"/> queda sin contraseña, a la espera del enlace
    /// de invitación.
    /// </summary>
    Task<Result<UserAccount>> CreateAsync(
        string email,
        Role role,
        string? password = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Define la contraseña de la cuenta sin pedir la anterior y quita el bloqueo. Invalida los enlaces de
    /// recuperación pendientes.
    /// </summary>
    Task<Result> SetPasswordAsync(
        UserId id,
        string password,
        CancellationToken cancellationToken = default);

    Task<Result<UserAccount>> UpdateAsync(
        UserId id,
        string email,
        Role role,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Activa o desactiva la cuenta. Al desactivarla dejan de servir sus enlaces de recuperación.
    /// </summary>
    Task SetActiveAsync(UserId id, bool isActive, CancellationToken cancellationToken = default);
}
