using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Audit;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Audit;

/// <summary>
/// Consulta de eventos de auditoría.
/// </summary>
public sealed class AuditQueries(IAuditEventReader events)
{
    public async Task<Result<Page<AuditEventRecord>>> ListAsync(
        AuditEventFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        if (filter.EntityId is not null && filter.EntityType is null)
        {
            return AuditErrors.EntityTypeRequired;
        }

        if (filter.ReferencesType is null != filter.ReferencesId is null)
        {
            return AuditErrors.ReferenceIncomplete;
        }

        if (filter.From >= filter.To)
        {
            return AuditErrors.InvalidDateRange;
        }

        return await events.ListAsync(filter, page, cancellationToken);
    }

    public async Task<Result<AuditEventRecord>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var found = await events.FindAsync(id, cancellationToken);

        if (found is null)
        {
            return AuditErrors.EventNotFound;
        }

        return found;
    }
}
