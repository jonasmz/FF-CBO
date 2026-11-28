using System.Text.Json;
using System.Text.Json.Serialization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;

namespace BuenaOnda.Infrastructure.Audit;

/// <summary>
/// Agrega los eventos al contexto de la aplicación, que los guarda junto con la operación auditada.
/// </summary>
internal sealed class AuditWriter(
    BuenaOndaDbContext dbContext,
    ICurrentUser currentUser,
    IOperationContext operation,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider timeProvider) : IAuditWriter
{
    private const int UserAgentMaxLength = 512;

    // Mismas convenciones que la API: nombres en camelCase y enumerados en UPPER_SNAKE_CASE.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper) },
    };

    public void Write(AuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        // Sin transacción, un guardado posterior podría persistir el evento separado de su operación.
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "La auditoría se escribe dentro de la transacción de la operación auditada.");
        }

        var actor = entry.Actor
            ?? (currentUser.UserId is { } userId ? AuditActor.User(userId) : AuditActor.System);
        // Fuera de una solicitud HTTP no hay IP ni agente de usuario.
        var httpContext = httpContextAccessor.HttpContext;

        dbContext.Add(new AuditEvent
        {
            UserId = actor.UserId?.Value,
            ActorType = actor.Type,
            EventType = entry.EventType,
            EntityType = entry.EntityType,
            EntityId = entry.EntityId,
            OperationId = operation.OperationId,
            OldValues = Serialize(entry.OldValues),
            NewValues = Serialize(entry.NewValues),
            Metadata = Serialize(entry.Metadata) ?? "{}",
            IpAddress = httpContext?.Connection.RemoteIpAddress,
            UserAgent = Truncate(httpContext?.Request.Headers.UserAgent.ToString()),
            OccurredAt = timeProvider.GetUtcNow(),
        });
    }

    private static string? Serialize(IReadOnlyDictionary<string, object?>? values) =>
        values is null ? null : JsonSerializer.Serialize(values, JsonOptions);

    private static string? Truncate(string? userAgent) => userAgent switch
    {
        null or "" => null,
        { Length: > UserAgentMaxLength } => userAgent[..UserAgentMaxLength],
        _ => userAgent,
    };
}
