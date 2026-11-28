using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Cambia los datos de un producto. El cambio de precio se audita aparte.
/// </summary>
public sealed class UpdateMenuItem(
    IMenuItemRepository menuItems,
    ICategoryRepository categories,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<MenuItemListing>> ExecuteAsync(
        long id,
        long categoryId,
        string? sku,
        string name,
        string? description,
        decimal price,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<MenuItemListing>(
            async token =>
            {
                var item = await menuItems.FindAsync(id, token);

                if (item is null)
                {
                    return CatalogErrors.MenuItemNotFound;
                }

                if (item.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return CatalogErrors.MenuItemModified;
                }

                var category = await categories.FindAsync(categoryId, token);

                if (category is null)
                {
                    return CatalogErrors.CategoryNotFound;
                }

                var oldPrice = item.Price;
                var oldValues = CatalogAudit.Values(item);
                var changed = item.Update(category, sku, name, description, price, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                var listing = new MenuItemListing(item, category.IsActive);

                if (!changed.Value)
                {
                    return listing;
                }

                if (item.Sku is not null && await menuItems.IsSkuTakenAsync(item.Sku, id, token))
                {
                    return CatalogErrors.MenuItemSkuTaken;
                }

                var newValues = CatalogAudit.Values(item);

                if (item.Price != oldPrice)
                {
                    audit.Write(CatalogAudit.OnMenuItem(CatalogAudit.PriceChanged, id) with
                    {
                        OldValues = new Dictionary<string, object?> { ["price"] = oldPrice.Amount },
                        NewValues = new Dictionary<string, object?> { ["price"] = item.Price.Amount },
                    });
                }

                // Si solo cambió el precio, alcanza con su evento.
                if (oldValues.Any(old => old.Key != "price" && !Equals(old.Value, newValues[old.Key])))
                {
                    audit.Write(CatalogAudit.OnMenuItem(CatalogAudit.MenuItemUpdated, id) with
                    {
                        OldValues = oldValues,
                        NewValues = newValues,
                    });
                }

                // La versión nueva queda asignada en la entidad al guardar.
                return listing;
            },
            cancellationToken);
}
