using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Marca un producto como disponible o no disponible. Repetir el estado actual no produce cambios.
/// </summary>
public sealed class SetMenuItemAvailability(
    IMenuItemRepository menuItems,
    ICategoryRepository categories,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<MenuItemListing>> ExecuteAsync(
        long id,
        bool isAvailable,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<MenuItemListing>(
            async token =>
            {
                var item = await menuItems.FindAsync(id, token);

                if (item is null)
                {
                    return CatalogErrors.MenuItemNotFound;
                }

                // La clave foránea garantiza que la categoría existe.
                var category = (await categories.FindAsync(item.CategoryId, token))!;
                var oldValues = CatalogAudit.Values(item);

                if (item.SetAvailability(isAvailable, timeProvider.GetUtcNow()))
                {
                    // La baja lógica tiene evento propio; la reactivación se registra como una edición.
                    var eventType = isAvailable
                        ? CatalogAudit.MenuItemUpdated
                        : CatalogAudit.MenuItemDeactivated;
                    audit.Write(CatalogAudit.OnMenuItem(eventType, id) with
                    {
                        OldValues = oldValues,
                        NewValues = CatalogAudit.Values(item),
                    });
                }

                return new MenuItemListing(item, category.IsActive);
            },
            cancellationToken);
}
