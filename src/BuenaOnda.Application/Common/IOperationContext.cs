namespace BuenaOnda.Application.Common;

/// <summary>
/// Operación en curso.
/// </summary>
public interface IOperationContext
{
    /// <summary>Identificador común a todo lo que registra una misma operación.</summary>
    Guid OperationId { get; }
}
