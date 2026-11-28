using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Cambia los datos y el estado de una categoría.
/// </summary>
public sealed class UpdateCategory(
    ICategoryRepository categories,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<Category>> ExecuteAsync(
        long id,
        string name,
        string? description,
        bool isActive,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<Category>(
            async token =>
            {
                var category = await categories.FindAsync(id, token);

                if (category is null)
                {
                    return CatalogErrors.CategoryNotFound;
                }

                if (category.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return CatalogErrors.CategoryModified;
                }

                var wasActive = category.IsActive;
                var oldValues = CatalogAudit.Values(category);
                var changed = category.Update(name, description, isActive, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return category;
                }

                if (await categories.IsNameTakenAsync(category.Name, id, token))
                {
                    return CatalogErrors.CategoryNameTaken;
                }

                // La baja lógica tiene evento propio; la reactivación se registra como una edición.
                var eventType = wasActive && !category.IsActive
                    ? CatalogAudit.CategoryDeactivated
                    : CatalogAudit.CategoryUpdated;
                audit.Write(CatalogAudit.OnCategory(eventType, id) with
                {
                    OldValues = oldValues,
                    NewValues = CatalogAudit.Values(category),
                });

                // La versión nueva queda asignada en la entidad al guardar.
                return category;
            },
            cancellationToken);
}
