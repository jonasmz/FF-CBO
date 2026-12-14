using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>Carga y baja de la imagen propia de un combo, con los mismos formatos que la de un producto.</summary>
public sealed class ComboImages(
    IComboRepository combos,
    IComboImageStore store,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public const string ImageChanged = "combos.image_changed";
    public const string ImageRemoved = "combos.image_removed";

    /// <summary>Carga o reemplaza la imagen. El tipo se reconoce por el contenido, no por lo declarado.</summary>
    public Task<Result<ComboDetails>> SetAsync(
        long id,
        byte[] content,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<ComboDetails>(
            async token =>
            {
                var contentType = MenuItemImages.Detect(content);

                if (contentType is null)
                {
                    return CatalogErrors.InvalidComboImage;
                }

                var combo = await combos.FindAsync(id, token);

                if (combo is null)
                {
                    return CatalogErrors.ComboNotFound;
                }

                await store.SaveAsync(id, new MenuItemImage(contentType, content), token);
                combo.SetImage(timeProvider.GetUtcNow());
                audit.Write(CatalogAudit.OnCombo(ImageChanged, id));

                return await DetailsAsync(combo, token);
            },
            cancellationToken);

    public Task<Result<ComboDetails>> RemoveAsync(long id, CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<ComboDetails>(
            async token =>
            {
                var combo = await combos.FindAsync(id, token);

                if (combo is null)
                {
                    return CatalogErrors.ComboNotFound;
                }

                if (combo.ClearImage(timeProvider.GetUtcNow()))
                {
                    await store.DeleteAsync(id, token);
                    audit.Write(CatalogAudit.OnCombo(ImageRemoved, id));
                }

                return await DetailsAsync(combo, token);
            },
            cancellationToken);

    // Se guarda antes de releer, para devolver la fecha y la versión nuevas.
    private async Task<ComboDetails> DetailsAsync(Combo combo, CancellationToken token)
    {
        await combos.SaveAsync(combo, token);

        return ComboDetails.From((await combos.FindListingAsync(combo.Id, token))!);
    }
}
