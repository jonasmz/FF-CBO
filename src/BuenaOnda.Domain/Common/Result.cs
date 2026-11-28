namespace BuenaOnda.Domain.Common;

/// <summary>
/// Resultado de una operación: éxito con un valor o fallo con un <see cref="DomainError"/>.
/// </summary>
public sealed class Result<T>
    where T : notnull
{
    private readonly T? _value;
    private readonly DomainError? _error;

    private Result(T value) => _value = value;

    private Result(DomainError error) => _error = error;

    public bool IsSuccess => _error is null;

    public bool IsFailure => !IsSuccess;

    /// <summary>Valor obtenido. Solo existe si la operación tuvo éxito.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Un resultado fallido no tiene valor.");

    /// <summary>Motivo del fallo. Solo existe si la operación falló.</summary>
    public DomainError Error => _error
        ?? throw new InvalidOperationException("Un resultado exitoso no tiene error.");

    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(value);
    }

    public static Result<T> Failure(DomainError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(error);
    }

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(DomainError error) => Failure(error);
}
