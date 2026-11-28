using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Audit;

/// <summary>
/// Lectura de los eventos registrados.
/// </summary>
public interface IAuditEventReader
{
    /// <summary>Eventos que cumplen el filtro, del más reciente al más antiguo.</summary>
    Task<Page<AuditEventRecord>> ListAsync(
        AuditEventFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<AuditEventRecord?> FindAsync(long id, CancellationToken cancellationToken = default);
}
