using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Consulta de categorías, activas e inactivas.
/// </summary>
public sealed class CategoryQueries(ICategoryRepository categories)
{
    public async Task<Page<CategoryDetails>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await categories.ListAsync(page, cancellationToken);

        return new Page<CategoryDetails>([.. found.Items.Select(CategoryDetails.From)], found.Total);
    }
}
