using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Da de alta un combo.
/// </summary>
public sealed class CreateCombo(
    IComboRepository combos,
    IMenuItemRepository menuItems,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<ComboDetails>> ExecuteAsync(
        string name,
        string? description,
        DiscountType discountType,
        decimal discountValue,
        IReadOnlyCollection<ComboLineData> items,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<ComboDetails>(
            async token =>
            {
                var lines = await ComboLines.LoadAsync(menuItems, items, token);

                if (lines.IsFailure)
                {
                    return lines.Error;
                }

                var created = Combo.Create(
                    name, description, discountType, discountValue, lines.Value, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created.Error;
                }

                var combo = created.Value;

                await combos.AddAsync(combo, token);
                audit.Write(CatalogAudit.OnCombo(CatalogAudit.ComboCreated, combo.Id) with
                {
                    NewValues = CatalogAudit.Values(combo),
                });

                var listing = await combos.FindListingAsync(combo.Id, token);

                return ComboDetails.From(listing!);
            },
            cancellationToken);
}
