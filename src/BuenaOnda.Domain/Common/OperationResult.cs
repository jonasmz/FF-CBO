namespace BuenaOnda.Domain.Common;

/// <summary>
/// Resultado de una operación sin valor: éxito o fallo con un <see cref="DomainError"/>.
/// </summary>
public sealed class Result
{
    private static readonly Result Successful = new(null);

    private readonly DomainError? _error;

    private Result(DomainError? error) => _error = error;

    public bool IsSuccess => _error is null;

    public bool IsFailure => !IsSuccess;

    /// <summary>Motivo del fallo. Solo existe si la operación falló.</summary>
    public DomainError Error => _error
        ?? throw new InvalidOperationException("Un resultado exitoso no tiene error.");

    public static Result Success() => Successful;

    public static Result Failure(DomainError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static implicit operator Result(DomainError error) => Failure(error);
}
