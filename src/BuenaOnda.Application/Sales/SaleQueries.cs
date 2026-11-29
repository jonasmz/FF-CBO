using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Consulta de ventas y de la ocupación de las mesas.
/// </summary>
public sealed class SaleQueries(ISaleRepository sales)
{
    public async Task<Result<SaleDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var sale = await sales.FindAsync(id, cancellationToken);

        return sale is null ? SalesErrors.SaleNotFound : SaleDetails.From(sale);
    }

    public Task<Page<TableOccupancy>> ListTableOccupancyAsync(
        PageRequest page,
        CancellationToken cancellationToken = default) =>
        sales.ListTableOccupancyAsync(page, cancellationToken);
}
