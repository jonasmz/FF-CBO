using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Sales;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class SaleRepository(BuenaOndaDbContext dbContext) : ISaleRepository
{
    public async Task<Page<Sale>> ListAsync(
        SaleFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = Apply(filter, dbContext.Set<Sale>().AsNoTracking());
        var total = await query.CountAsync(cancellationToken);
        var sales = await query
            .OrderByDescending(sale => sale.OpenedAt)
            .ThenByDescending(sale => sale.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Include(sale => sale.Payments)
            // Los confirmados bastan para el saldo.
            .Include(sale => sale.Adjustments.Where(
                adjustment => adjustment.Status == AdjustmentStatus.Confirmed))
            // Una sola consulta, para que lo cobrado sea del mismo momento que los totales.
            .AsSingleQuery()
            .ToListAsync(cancellationToken);

        return new Page<Sale>(sales, total);
    }

    public Task<Sale?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Sale>()
            .Include(sale => sale.Items)
            .Include(sale => sale.Combos)
            .Include(sale => sale.Discounts)
            .ThenInclude(applied => applied.Discount)
            .Include(sale => sale.Payments)
            .Include(sale => sale.Adjustments)
            // Una sola consulta: sin bloqueo, todo lo incluido y los totales deben ser del mismo momento.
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
        var sale = await FindAsync(id, cancellationToken);

        if (sale is not null)
        {
            // Aparte, para no multiplicar las filas de la consulta anterior: EF los une a la venta.
            await dbContext.Set<Refund>()
                .Where(refund => refund.SaleId == id)
                .Include(refund => refund.Items)
                .Include(refund => refund.Payments)
                .AsSplitQuery()
                .LoadAsync(cancellationToken);
        }

        return sale;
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

    // Solo se agregan las condiciones pedidas, para que PostgreSQL pueda usar los índices.
    private IQueryable<Sale> Apply(SaleFilter filter, IQueryable<Sale> query)
    {
        if (filter.Status is { } status)
        {
            query = query.Where(sale => sale.Status == status);
        }

        if (filter.TableId is { } tableId)
        {
            query = query.Where(sale => sale.TableId == tableId);
        }

        if (filter.EmployeeId is { } employeeId)
        {
            query = query.Where(sale => sale.EmployeeId == employeeId);
        }

        if (filter.WithDebt)
        {
            // El saldo no se guarda: es el total menos ajustes confirmados y cobros (Sale.BalanceAmount).
            // EF no suma importes convertidos a Money, así que las ventas se eligen con SQL.
            var withDebt = dbContext.Database.SqlQuery<long>(
                $"""
                SELECT s.id AS "Value"
                FROM sales s
                WHERE s.status = 'COMPLETED'
                  AND s.total_amount
                      - COALESCE((SELECT SUM(a.amount) FROM sale_adjustments a
                                  WHERE a.sale_id = s.id AND a.status = 'CONFIRMED'), 0)
                      - COALESCE((SELECT SUM(p.amount) FROM sale_payments p WHERE p.sale_id = s.id), 0) > 0
                """);

            query = query.Where(sale => withDebt.Contains(sale.Id));
        }

        if (filter.WithCourtesy)
        {
            query = query.Where(sale => sale.Adjustments.Any(adjustment =>
                adjustment.AdjustmentType == AdjustmentType.Courtesy && adjustment.Status == AdjustmentStatus.Confirmed));
        }

        // La base solo admite instantes en UTC.
        if (filter.From?.ToUniversalTime() is { } from)
        {
            query = query.Where(sale => sale.OpenedAt >= from);
        }

        if (filter.To?.ToUniversalTime() is { } to)
        {
            query = query.Where(sale => sale.OpenedAt < to);
        }

        return query;
    }

    // La venta ya está seguida por el contexto: basta con guardar.
    public Task SaveAsync(Sale sale, CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
