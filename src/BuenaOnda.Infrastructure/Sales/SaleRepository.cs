using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Sales;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class SaleRepository(BuenaOndaDbContext dbContext) : ISaleRepository
{
    public Task<Sale?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Sale>()
            .Include(sale => sale.Items)
            .Include(sale => sale.Discounts)
            .ThenInclude(applied => applied.Discount)
            .Include(sale => sale.Payments)
            // Una sola consulta: sin bloqueo, líneas, descuentos, cobros y totales deben ser del mismo momento.
            .AsSingleQuery()
            .SingleOrDefaultAsync(sale => sale.Id == id, cancellationToken);

    public async Task<Sale?> LockAsync(long id, CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Una venta solo se modifica dentro de una transacción.");
        }

        // El bloqueo va aparte: SELECT * no trae la columna xmin que usa la versión.
        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM sales WHERE id = {id} FOR NO KEY UPDATE",
            cancellationToken);

        // Consulta posterior al bloqueo: ve lo que confirmaron las transacciones anteriores.
        return await FindAsync(id, cancellationToken);
    }

    public Task<bool> IsTableOccupiedAsync(long tableId, CancellationToken cancellationToken = default) =>
        dbContext.Set<Sale>().AnyAsync(
            sale => sale.TableId == tableId && sale.Status == SaleStatus.Open,
            cancellationToken);

    public async Task<Page<TableOccupancy>> ListTableOccupancyAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var openSales = dbContext.Set<Sale>().Where(sale => sale.Status == SaleStatus.Open);

        // Una consulta, para que la ocupación de la página sea coherente.
        var query = dbContext.Set<DiningTable>()
            .AsNoTracking()
            .Where(table => table.IsActive || openSales.Any(sale => sale.TableId == table.Id));

        var total = await query.CountAsync(cancellationToken);
        var tables = await query
            .OrderBy(table => table.TableNumber)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(table => new TableOccupancy(
                table.Id,
                table.TableNumber,
                table.Name,
                table.Capacity,
                table.IsActive,
                openSales.Where(sale => sale.TableId == table.Id)
                    .Select(sale => (long?)sale.Id)
                    .SingleOrDefault()))
            .ToListAsync(cancellationToken);

        return new Page<TableOccupancy>(tables, total);
    }

    public async Task AddAsync(Sale sale, CancellationToken cancellationToken = default)
    {
        dbContext.Add(sale);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // La venta ya está seguida por el contexto: basta con guardar.
    public Task SaveAsync(Sale sale, CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
