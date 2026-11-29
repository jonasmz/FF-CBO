using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Consulta de proveedores, activos e inactivos.
/// </summary>
public sealed class SupplierQueries(ISupplierRepository suppliers)
{
    public async Task<Page<SupplierDetails>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await suppliers.ListAsync(page, cancellationToken);

        return new Page<SupplierDetails>([.. found.Items.Select(SupplierDetails.From)], found.Total);
    }
}
