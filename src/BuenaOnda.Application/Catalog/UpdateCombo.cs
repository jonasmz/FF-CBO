using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Reemplaza los datos, los productos y el estado de un combo.
/// </summary>
public sealed class UpdateCombo(
    IComboRepository combos,
    IMenuItemRepository menuItems,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<ComboDetails>> ExecuteAsync(
        long id,
        string name,
        string? description,
        DiscountType discountType,
        decimal discountValue,
        IReadOnlyCollection<ComboLineData> items,
        bool isActive,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<ComboDetails>(
            async token =>
            {
                var combo = await combos.FindAsync(id, token);

                if (combo is null)
                {
                    return CatalogErrors.ComboNotFound;
                }

                if (combo.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return CatalogErrors.ComboModified;
                }

                var lines = await ComboLines.LoadAsync(menuItems, items, token);

                if (lines.IsFailure)
                {
                    return lines.Error;
                }

                var oldValues = CatalogAudit.Values(combo);
                var changed = combo.Update(
                    name, description, discountType, discountValue, lines.Value, isActive,
                    timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (changed.Value)
                {
                    audit.Write(CatalogAudit.OnCombo(CatalogAudit.ComboChanged, id) with
                    {
                        OldValues = oldValues,
                        NewValues = CatalogAudit.Values(combo),
                    });

                    // La respuesta necesita la versión nueva.
                    await combos.SaveAsync(combo, token);
                }

                var listing = await combos.FindListingAsync(id, token);

                return ComboDetails.From(listing!);
            },
            cancellationToken);
}
