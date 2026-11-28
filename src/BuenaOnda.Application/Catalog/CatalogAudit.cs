using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Catalog;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Eventos de auditoría del módulo de catálogo.
/// </summary>
public static class CatalogAudit
{
    public const string CategoryEntity = "category";

    public const string CategoryCreated = "categories.created";
    public const string CategoryUpdated = "categories.updated";
    public const string CategoryDeactivated = "categories.deactivated";

    /// <summary>Datos auditables de una categoría.</summary>
    internal static Dictionary<string, object?> Values(Category category) => new()
    {
        ["name"] = category.Name,
        ["description"] = category.Description,
        ["isActive"] = category.IsActive,
    };

    /// <summary>Evento sobre una categoría.</summary>
    internal static AuditEntry OnCategory(string eventType, long categoryId) =>
        new(eventType, CategoryEntity, categoryId);
}
