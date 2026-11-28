using System.Text.RegularExpressions;

namespace BuenaOnda.Application.Audit;

/// <summary>
/// Evento que un caso de uso declara: qué pasó, sobre qué entidad y con qué valores.
/// </summary>
/// <remarks>
/// Solo se guarda lo que se incluye aquí. Nunca contraseñas, hashes, tokens ni claves (RN-02-05).
/// </remarks>
public sealed partial record AuditEntry
{
    private const int MaxTypeLength = 100;

    /// <param name="eventType">Con formato <c>modulo.accion</c> (<c>sales.completed</c>).</param>
    /// <param name="entityType">Tipo de la entidad afectada.</param>
    /// <param name="entityId">Identificador de la entidad, si el evento refiere a una.</param>
    public AuditEntry(string eventType, string entityType, long? entityId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(eventType.Length, MaxTypeLength, nameof(eventType));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(entityType.Length, MaxTypeLength, nameof(entityType));

        if (!EventTypeFormat().IsMatch(eventType))
        {
            throw new ArgumentException("El tipo de evento usa el formato 'modulo.accion'.", nameof(eventType));
        }

        EventType = eventType;
        EntityType = entityType;
        EntityId = entityId;
    }

    public string EventType { get; }

    public string EntityType { get; }

    public long? EntityId { get; }

    /// <summary>
    /// Autor, cuando no es el usuario de la solicitud. Sin valor, es el usuario autenticado o, si no hay
    /// ninguno, el sistema.
    /// </summary>
    public AuditActor? Actor { get; init; }

    /// <summary>Valores anteriores a la operación.</summary>
    public IReadOnlyDictionary<string, object?>? OldValues { get; init; }

    /// <summary>Valores resultantes de la operación.</summary>
    public IReadOnlyDictionary<string, object?>? NewValues { get; init; }

    /// <summary>Datos adicionales del contexto.</summary>
    public IReadOnlyDictionary<string, object?>? Metadata { get; init; }

    [GeneratedRegex(@"^[a-z]+(_[a-z]+)*\.[a-z]+(_[a-z]+)*\z")]
    private static partial Regex EventTypeFormat();
}
