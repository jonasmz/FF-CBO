using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Da de alta una categoría.
/// </summary>
public sealed class CreateCategory(
    ICategoryRepository categories,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<Category>> ExecuteAsync(
        string name,
        string? description,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<Category>(
            async token =>
            {
                var created = Category.Create(name, description, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created;
                }

                var category = created.Value;

                // El índice único cubre las altas simultáneas; esta consulta da el motivo preciso.
                if (await categories.IsNameTakenAsync(category.Name, cancellationToken: token))
                {
                    return CatalogErrors.CategoryNameTaken;
                }

                await categories.AddAsync(category, token);
                audit.Write(CatalogAudit.OnCategory(CatalogAudit.CategoryCreated, category.Id) with
                {
                    NewValues = CatalogAudit.Values(category),
                });

                return category;
            },
            cancellationToken);
}
