using BuenaOnda.Application.Common;

namespace BuenaOnda.Api.Common;

/// <summary>
/// Genera un identificador por ámbito, es decir, uno por solicitud.
/// </summary>
/// <remarks>No reutiliza el de correlación, que puede venir del cliente.</remarks>
internal sealed class OperationContext : IOperationContext
{
    public Guid OperationId { get; } = Guid.NewGuid();
}
