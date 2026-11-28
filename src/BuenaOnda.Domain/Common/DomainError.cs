namespace BuenaOnda.Domain.Common;

/// <summary>
/// Naturaleza de un error. Cada adaptador de entrada decide cómo presentarla.
/// </summary>
public enum DomainErrorType
{
    /// <summary>Formato o datos inválidos.</summary>
    Validation,

    /// <summary>Recurso inexistente.</summary>
    NotFound,

    /// <summary>Conflicto de estado, unicidad o concurrencia.</summary>
    Conflict,

    /// <summary>Regla de negocio incumplida.</summary>
    BusinessRule,

    /// <summary>No se pudo comprobar la identidad de quien pide la operación.</summary>
    Unauthenticated,

    /// <summary>La identidad se conoce, pero no tiene permiso.</summary>
    Forbidden,
}

/// <summary>
/// Error esperado de una operación.
/// </summary>
public sealed record DomainError
{
    private DomainError(string code, string message, DomainErrorType type)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        Code = code;
        Message = message;
        Type = type;
    }

    /// <summary>Código estable, con la forma <c>modulo.motivo</c> (<c>sales.already_completed</c>).</summary>
    public string Code { get; }

    /// <summary>Mensaje para el usuario, en español.</summary>
    public string Message { get; }

    public DomainErrorType Type { get; }

    public static DomainError Validation(string code, string message) =>
        new(code, message, DomainErrorType.Validation);

    public static DomainError NotFound(string code, string message) =>
        new(code, message, DomainErrorType.NotFound);

    public static DomainError Conflict(string code, string message) =>
        new(code, message, DomainErrorType.Conflict);

    public static DomainError BusinessRule(string code, string message) =>
        new(code, message, DomainErrorType.BusinessRule);

    public static DomainError Unauthenticated(string code, string message) =>
        new(code, message, DomainErrorType.Unauthenticated);

    public static DomainError Forbidden(string code, string message) =>
        new(code, message, DomainErrorType.Forbidden);
}
