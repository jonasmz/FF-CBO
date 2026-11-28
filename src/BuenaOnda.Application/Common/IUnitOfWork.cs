using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Common;

/// <summary>
/// Transacción de un caso de uso. No admite anidamiento.
/// </summary>
/// <remarks>
/// Si la operación termina con éxito, guarda los cambios y confirma. Si devuelve un fallo o lanza una
/// excepción, revierte todo. Una violación de unicidad o un conflicto de concurrencia revierten la
/// transacción y se devuelven como un fallo de tipo <see cref="DomainErrorType.Conflict"/>.
/// </remarks>
public interface IUnitOfWork
{
    /// <summary>
    /// Ejecuta la operación en una transacción que solo se confirma si el resultado es exitoso.
    /// </summary>
    Task<Result<T>> ExecuteAsync<T>(
        Func<CancellationToken, Task<Result<T>>> operation,
        CancellationToken cancellationToken = default)
        where T : notnull;

    /// <summary>
    /// Como la anterior, pero además guarda y confirma los fallos que el caso de uso indique de forma
    /// explícita (por ejemplo, un intento de sesión fallido que debe quedar registrado).
    /// </summary>
    /// <param name="operation">Trabajo del caso de uso.</param>
    /// <param name="commitFailureWhen">Devuelve <c>true</c> para los errores cuyos cambios se conservan.</param>
    /// <param name="cancellationToken">Cancelación de la operación.</param>
    Task<Result<T>> ExecuteAsync<T>(
        Func<CancellationToken, Task<Result<T>>> operation,
        Func<DomainError, bool> commitFailureWhen,
        CancellationToken cancellationToken = default)
        where T : notnull;

    /// <summary>
    /// Para operaciones sin valor. La transacción solo se confirma si el resultado es exitoso.
    /// </summary>
    Task<Result> ExecuteAsync(
        Func<CancellationToken, Task<Result>> operation,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(operation, static _ => false, cancellationToken);

    /// <summary>
    /// Para operaciones sin valor, confirmando también los fallos indicados.
    /// </summary>
    async Task<Result> ExecuteAsync(
        Func<CancellationToken, Task<Result>> operation,
        Func<DomainError, bool> commitFailureWhen,
        CancellationToken cancellationToken = default)
    {
        var result = await ExecuteAsync<bool>(
            async token =>
            {
                var outcome = await operation(token);

                if (outcome.IsFailure)
                {
                    return outcome.Error;
                }

                return true;
            },
            commitFailureWhen,
            cancellationToken);

        return result.IsSuccess ? Result.Success() : result.Error;
    }
}
