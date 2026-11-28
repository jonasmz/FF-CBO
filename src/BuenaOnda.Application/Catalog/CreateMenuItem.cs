using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Da de alta un producto.
/// </summary>
public sealed class CreateMenuItem(
    IMenuItemRepository menuItems,
    ICategoryRepository categories,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<MenuItemListing>> ExecuteAsync(
        long categoryId,
        string? sku,
        string name,
        string? description,
        decimal price,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<MenuItemListing>(
            async token =>
            {
                var category = await categories.FindAsync(categoryId, token);

                if (category is null)
                {
                    return CatalogErrors.CategoryNotFound;
                }

                var created = MenuItem.Create(category, sku, name, description, price, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created.Error;
                }

                var item = created.Value;

                // El índice único cubre las altas simultáneas; esta consulta da el motivo preciso.
                if (item.Sku is not null && await menuItems.IsSkuTakenAsync(item.Sku, cancellationToken: token))
                {
                    return CatalogErrors.MenuItemSkuTaken;
                }

                await menuItems.AddAsync(item, token);
                audit.Write(CatalogAudit.OnMenuItem(CatalogAudit.MenuItemCreated, item.Id) with
                {
                    NewValues = CatalogAudit.Values(item),
                });

                return new MenuItemListing(item, category.IsActive);
            },
            cancellationToken);
}
