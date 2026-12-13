using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>Producto y cantidad de un combo, como llegan en la solicitud.</summary>
public sealed record ComboLineData(long MenuItemId, decimal Quantity);

internal static class ComboLines
{
    /// <summary>Carga los productos de las líneas; uno inexistente responde 404.</summary>
    public static async Task<Result<IReadOnlyList<ComboLine>>> LoadAsync(
        IMenuItemRepository menuItems,
        IReadOnlyCollection<ComboLineData> lines,
        CancellationToken cancellationToken)
    {
        var loaded = new List<ComboLine>(lines.Count);

        foreach (var line in lines)
        {
            var menuItem = await menuItems.FindAsync(line.MenuItemId, cancellationToken);

            if (menuItem is null)
            {
                return CatalogErrors.MenuItemNotFound;
            }

            loaded.Add(new ComboLine(menuItem, line.Quantity));
        }

        return loaded;
    }
}
