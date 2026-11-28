namespace BuenaOnda.Application.Audit;

/// <summary>
/// Registra eventos de auditoría.
/// </summary>
public interface IAuditWriter
{
    /// <summary>
    /// Agrega el evento a la transacción en curso: se guarda si esta se confirma y se descarta si se
    /// revierte.
    /// </summary>
    /// <exception cref="InvalidOperationException">No hay una transacción en curso.</exception>
    void Write(AuditEntry entry);
}
