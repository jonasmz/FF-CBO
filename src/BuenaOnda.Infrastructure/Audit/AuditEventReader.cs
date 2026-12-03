using System.Linq.Expressions;
using System.Text.Json;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Audit;

internal sealed class AuditEventReader(BuenaOndaDbContext dbContext) : IAuditEventReader
{
    public async Task<Page<AuditEventRecord>> ListAsync(
        AuditEventFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = Apply(filter, dbContext.Set<AuditEvent>().AsNoTracking());
        var total = await query.CountAsync(cancellationToken);
        var events = await query
            .OrderByDescending(audit => audit.OccurredAt)
            .ThenByDescending(audit => audit.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<AuditEventRecord>([.. events.Select(ToRecord)], total);
    }

    public async Task<AuditEventRecord?> FindAsync(long id, CancellationToken cancellationToken = default)
    {
        var found = await dbContext.Set<AuditEvent>().AsNoTracking()
            .SingleOrDefaultAsync(audit => audit.Id == id, cancellationToken);

        return found is null ? null : ToRecord(found);
    }

    // Solo se agregan las condiciones pedidas, para que PostgreSQL pueda usar los índices.
    private static IQueryable<AuditEvent> Apply(AuditEventFilter filter, IQueryable<AuditEvent> query)
    {
        if (filter.UserId is { Value: var userId })
        {
            query = query.Where(audit => audit.UserId == userId);
        }

        if (filter.EntityType is { } entityType)
        {
            query = query.Where(audit => audit.EntityType == entityType);
        }

        if (filter.EntityId is { } entityId)
        {
            query = query.Where(audit => audit.EntityId == entityId);
        }

        if (filter.EventType is { } eventType)
        {
            query = query.Where(audit => audit.EventType == eventType);
        }

        if (filter.OperationId is { } operationId)
        {
            query = query.Where(audit => audit.OperationId == operationId);
        }

        if (filter.ReferencesType is { } referencesType && filter.ReferencesId is { } referencesId)
        {
            Expression<Func<AuditEvent, bool>>? references = null;

            foreach (var field in AuditReferences.FieldsFor(referencesType))
            {
                var json = $"{{\"{field}\":{referencesId}}}";
                Expression<Func<AuditEvent, bool>> one = audit =>
                    (audit.NewValues != null && EF.Functions.JsonContains(audit.NewValues, json))
                    || (audit.OldValues != null && EF.Functions.JsonContains(audit.OldValues, json))
                    || EF.Functions.JsonContains(audit.Metadata, json);

                references = references is null ? one : Or(references, one);
            }

            // Sin campos conocidos para ese tipo, nada puede referirlo.
            query = references is null ? query.Where(_ => false) : query.Where(references);
        }

        // La base solo admite instantes en UTC.
        if (filter.From?.ToUniversalTime() is { } from)
        {
            query = query.Where(audit => audit.OccurredAt >= from);
        }

        if (filter.To?.ToUniversalTime() is { } to)
        {
            query = query.Where(audit => audit.OccurredAt < to);
        }

        return query;
    }

    private static Expression<Func<AuditEvent, bool>> Or(
        Expression<Func<AuditEvent, bool>> left,
        Expression<Func<AuditEvent, bool>> right)
    {
        var audit = left.Parameters[0];
        var body = Expression.OrElse(left.Body, new ParameterReplacer(right.Parameters[0], audit).Visit(right.Body));

        return Expression.Lambda<Func<AuditEvent, bool>>(body, audit);
    }

    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }

    private static AuditEventRecord ToRecord(AuditEvent audit) => new(
        audit.Id,
        audit.UserId is { } userId ? new UserId(userId) : null,
        audit.ActorType,
        audit.EventType,
        audit.EntityType,
        audit.EntityId,
        audit.OperationId,
        ParseOptional(audit.OldValues),
        ParseOptional(audit.NewValues),
        Parse(audit.Metadata),
        audit.IpAddress?.ToString(),
        audit.UserAgent,
        audit.OccurredAt);

    private static JsonElement? ParseOptional(string? json) => json is null ? null : Parse(json);

    private static JsonElement Parse(string json) => JsonSerializer.Deserialize<JsonElement>(json);
}
