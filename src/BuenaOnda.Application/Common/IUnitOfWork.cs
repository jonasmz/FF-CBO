namespace BuenaOnda.Application.Common;

/// <summary>
/// Transacción de un caso de uso.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Ejecuta la operación en una transacción. Si termina sin excepciones, guarda los cambios y confirma,
    /// sea cual sea el valor devuelto. Si lanza una excepción, revierte todo. No admite anidamiento.
    /// </summary>
    /// <remarks>
    /// Como un resultado fallido también se confirma, el caso de uso debe validar antes de modificar datos.
    /// </remarks>
    Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}
